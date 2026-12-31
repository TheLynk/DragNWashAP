// The body of the dragon: zones of the bones, dirt of each zone, zone of a point.
// The method comes from our test mod DnW AP Probe, and was confirmed in the game.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using DnWArchipelago.Core;
using UnityEngine;

namespace DnWArchipelago.Game
{
    internal enum BodyZone : byte { Other, Head, Wings, Body, Tail, FrontLeft, FrontRight, BackLeft, BackRight, PawUnknown, Intimate, Torso }

    internal sealed partial class Body
    {
        private const int MaskSize = 256;
        private const float Cell = 0.08f;
        private static readonly int CleaningMask = Shader.PropertyToID("_CleaningMask"), RinsingMask = Shader.PropertyToID("_RinsingMask"), DirtyMap = Shader.PropertyToID("_DirtyMap");
        private static Material _evaluation;
        private static RenderTexture _target;
        private static Texture2D _read;

        public readonly SkinnedMeshRenderer Skin;
        public readonly int[] Dirty = new int[12], Cleaned = new int[12];
        private readonly byte[] _boneZone;
        private readonly byte[] _map = new byte[MaskSize * MaskSize];   // zone + 1 of each texel, 0 = nothing
        private readonly byte[] _vertexZone;
        private readonly Zone[] _vertexEdge;   // zones of the triangles around each vertex
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly Mesh _baked = new Mesh();
        private readonly Dictionary<long, List<int>> _cells = new Dictionary<long, List<int>>();
        private Vector3[] _vertices;
        private float _bakedAt = -1f;

        public Body(SkinnedMeshRenderer skin)
        {
            Skin = skin;
            Transform[] bones = skin.bones;
            _boneZone = new byte[bones.Length];
            for (int i = 0; i < bones.Length; i++) _boneZone[i] = bones[i] != null ? (byte)ZoneOfBone(bones[i].name) : (byte)0;
            Mesh mesh = skin.sharedMesh;
            Vector2[] uv = mesh.uv;
            BoneWeight[] weights = mesh.boneWeights;
            int[] tris = mesh.triangles;
            _vertexZone = new byte[mesh.vertexCount];
            _vertexEdge = new Zone[mesh.vertexCount];
            for (int i = 0; i < weights.Length && i < _vertexZone.Length; i++) _vertexZone[i] = OfBone(weights[i].boneIndex0);
            if (uv.Length != mesh.vertexCount || weights.Length != mesh.vertexCount) return;
            for (int t = 0; t + 2 < tris.Length; t += 3)
            {
                int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                byte zone = OfBone(MainBone(weights[a], weights[b], weights[c]));
                Zone wash = ToZone((BodyZone)zone);
                _vertexEdge[a] |= wash; _vertexEdge[b] |= wash; _vertexEdge[c] |= wash;
                Fill(uv[a], uv[b], uv[c], (byte)(zone + 1));
            }
        }

        public void Destroy() { EndGrey(); EndShade(); UnityEngine.Object.Destroy(_baked); if (_lockedMesh != null) UnityEngine.Object.Destroy(_lockedMesh); if (_closed != null) UnityEngine.Object.Destroy(_closed); }

        // ------------------------------------------------------------ adult content off

        private Mesh _closed;

        /// <summary>Gives the dragon a copy of its mesh with flat skin in place of the intimate part.
        /// Conrad needs it: with small bones only, a hole stays. Call it after the zones are read.</summary>
        public string CloseSkin()
        {
            Mesh mesh = Skin.sharedMesh;
            BoneWeight[] weights = mesh.boneWeights;
            Vector3[] vertices = mesh.vertices;
            var points = new double[vertices.Length * 3];
            var part = new double[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                points[3 * i] = vertices[i].x; points[3 * i + 1] = vertices[i].y; points[3 * i + 2] = vertices[i].z;
                foreach (var w in Weights(weights[i])) if (OfBone(w.Key) == (byte)BodyZone.Intimate) part[i] += w.Value;
            }
            var triangles = new int[mesh.subMeshCount][];
            for (int s = 0; s < triangles.Length; s++) triangles[s] = mesh.GetTriangles(s);
            var cap = new MeshCap(points, triangles, part, 0.3);

            Vector3[] normals = mesh.normals;
            var oldNormals = (Vector3[])normals.Clone();
            var oldWeights = (BoneWeight[])weights.Clone();
            for (int i = 0; i < vertices.Length; i++)
            {
                if (cap.Removed[i])
                {
                    vertices[i] = new Vector3((float)cap.Points[3 * i], (float)cap.Points[3 * i + 1], (float)cap.Points[3 * i + 2]);
                    int[] ring = cap.Ring[i];
                    weights[i] = SkinOnly(ring.Select(r => oldWeights[r]), oldWeights[i]);
                    if (normals.Length == vertices.Length) { Vector3 sum = Vector3.zero; foreach (int r in ring) sum += oldNormals[r]; normals[i] = sum.normalized; }
                }
                else if (part[i] > 0) weights[i] = SkinOnly(new[] { oldWeights[i] }, oldWeights[i]);
            }
            _closed = UnityEngine.Object.Instantiate(mesh);
            _closed.name = mesh.name;
            _closed.vertices = vertices;
            if (normals.Length == vertices.Length) _closed.normals = normals;
            _closed.boneWeights = weights;
            for (int s = 0; s < triangles.Length; s++) if (cap.NewTriangles[s].Count > 0) _closed.SetTriangles(triangles[s].Concat(cap.NewTriangles[s]).ToArray(), s);
            KeepShapes(mesh, _closed, cap.Removed);
            Skin.sharedMesh = _closed;
            return cap.Removed.Count(r => r) + " of " + vertices.Length + " vertices, " + cap.Caps + " caps, " + cap.Islands + " separate pieces, " + cap.Openings + " openings closed, " + mesh.blendShapeCount + " shapes";
        }

        private static IEnumerable<KeyValuePair<int, float>> Weights(BoneWeight w)
        {
            yield return new KeyValuePair<int, float>(w.boneIndex0, w.weight0); yield return new KeyValuePair<int, float>(w.boneIndex1, w.weight1);
            yield return new KeyValuePair<int, float>(w.boneIndex2, w.weight2); yield return new KeyValuePair<int, float>(w.boneIndex3, w.weight3);
        }

        // The four strongest bones, without the intimate ones.
        private BoneWeight SkinOnly(IEnumerable<BoneWeight> list, BoneWeight otherwise)
        {
            var score = new Dictionary<int, float>();
            foreach (BoneWeight w in list) foreach (var b in Weights(w)) if (OfBone(b.Key) != (byte)BodyZone.Intimate) Add(score, b.Key, b.Value);
            var best = score.OrderByDescending(x => x.Value).Take(4).ToArray();
            float sum = best.Sum(x => x.Value);
            if (sum <= 0f) return otherwise;
            var r = new BoneWeight { boneIndex0 = best[0].Key, weight0 = best[0].Value / sum };
            if (best.Length > 1) { r.boneIndex1 = best[1].Key; r.weight1 = best[1].Value / sum; }
            if (best.Length > 2) { r.boneIndex2 = best[2].Key; r.weight2 = best[2].Value / sum; }
            if (best.Length > 3) { r.boneIndex3 = best[3].Key; r.weight3 = best[3].Value / sum; }
            return r;
        }

        // The shapes of the face stay. They must not move the removed vertices.
        private static void KeepShapes(Mesh from, Mesh to, bool[] removed)
        {
            if (from.blendShapeCount == 0) return;
            to.ClearBlendShapes();
            Vector3[] a = new Vector3[from.vertexCount], b = new Vector3[from.vertexCount], c = new Vector3[from.vertexCount];
            for (int s = 0; s < from.blendShapeCount; s++)
                for (int f = 0; f < from.GetBlendShapeFrameCount(s); f++)
                {
                    from.GetBlendShapeFrameVertices(s, f, a, b, c);
                    for (int i = 0; i < removed.Length; i++) if (removed[i]) a[i] = b[i] = c[i] = Vector3.zero;
                    to.AddBlendShapeFrame(from.GetBlendShapeName(s), from.GetBlendShapeFrameWeight(s, f), a, b, c);
                }
        }
        private byte OfBone(int bone) { return bone >= 0 && bone < _boneZone.Length ? _boneZone[bone] : (byte)0; }

        // ------------------------------------------------------------ zones

        public static Zone ToZone(BodyZone z)
        {
            switch (z)
            {
                case BodyZone.Head: return Zone.Head;
                case BodyZone.Body: case BodyZone.Intimate: case BodyZone.Wings: return Zone.Belly;
                case BodyZone.Tail: case BodyZone.Torso: return Zone.Tail;    // Torso: washed with the tail, see ZoneOfBone
                case BodyZone.FrontLeft: return Zone.FrontLeft;
                case BodyZone.FrontRight: return Zone.FrontRight;
                case BodyZone.BackLeft: return Zone.BackLeft;
                case BodyZone.BackRight: return Zone.BackRight;
                default: return Zone.None;
            }
        }

        public static BodyZone ZoneOfBone(string name)
        {
            string n = name.ToLowerInvariant();
            if (Has(n, "penis", "dick", "cock", "ball", "testic", "sheath", "knot", "genital", "scrot", "spline_twist", "tail_00_dupli")) return BodyZone.Intimate;
            // Ryan: side bones c_tail_00/01 .l/.r (confirmed in the game).
            if ((n.StartsWith("c_tail_00.") || n.StartsWith("c_tail_01.")) && (n.EndsWith(".l") || n.EndsWith(".r"))) return BodyZone.Intimate;
            if (Has(n, "s-neck")) return BodyZone.Head;             // neck of Alexander, even "s-neck_tail"
            if (Has(n, "backfin", "groin")) return BodyZone.Body;
            // Conrad: c_spline_01 and _02 are between the pelvis and the neck. A touch there is a touch of the belly.
            // For the wash they stay with the tail: the checks of the APWorld were measured this way.
            if (Has(n, "c_spline")) return BodyZone.Torso;
            if (Has(n, "tail", "c_fin")) return BodyZone.Tail;
            if (Has(n, "wing")) return BodyZone.Wings;
            if (Has(n, "bot_bend")) return BodyZone.Body;
            bool toe = Has(n, "toe");
            // The front legs of Conrad have names of back legs with "_dupli_001".
            bool dupli = Has(n, "dupli") && Has(n, "thigh", "leg", "foot", "toe");
            bool front = dupli || (!toe && Has(n, "arm", "hand", "finger", "thumb", "index", "pinky", "middle", "ring", "shoulder", "clavicle", "elbow", "wrist"));
            bool back = !dupli && (toe || Has(n, "leg", "thigh", "calf", "shin", "foot", "knee", "ankle", "hind"));
            if (front || back)
            {
                int side = Side(name);
                if (side == 0) return BodyZone.PawUnknown;
                return front ? (side < 0 ? BodyZone.FrontLeft : BodyZone.FrontRight) : (side < 0 ? BodyZone.BackLeft : BodyZone.BackRight);
            }
            if (Has(n, "head", "neck", "jaw", "eye", "c_ear", "horn", "tong", "snout", "mouth", "brow", "lip", "nose", "teeth", "cheek", "chin", "skull")) return BodyZone.Head;
            if (Has(n, "spine", "chest", "belly", "hip", "pelvis", "stomach", "torso", "root", "body", "breast", "rib", "butt")) return BodyZone.Body;
            return BodyZone.Other;
        }

        private static bool Has(string n, params string[] words) { foreach (string w in words) if (n.Contains(w)) return true; return false; }

        /// <summary>-1 = left, 1 = right, 0 = unknown.</summary>
        public static int Side(string name)
        {
            var token = new StringBuilder();
            for (int i = 0; i <= name.Length; i++)
            {
                char c = i < name.Length ? name[i] : '.';
                if (!char.IsLetterOrDigit(c) || (char.IsUpper(c) && i > 0 && char.IsLower(name[i - 1])))
                {
                    string t = token.ToString().ToLowerInvariant();
                    if (t == "l" || t == "left") return -1;
                    if (t == "r" || t == "right") return 1;
                    token.Length = 0;
                }
                if (char.IsLetterOrDigit(c)) token.Append(c);
            }
            return 0;
        }

        private static int MainBone(BoneWeight a, BoneWeight b, BoneWeight c)
        {
            var score = new Dictionary<int, float>();
            foreach (BoneWeight w in new[] { a, b, c }) { Add(score, w.boneIndex0, w.weight0); Add(score, w.boneIndex1, w.weight1); Add(score, w.boneIndex2, w.weight2); Add(score, w.boneIndex3, w.weight3); }
            int best = -1; float top = -1f;
            foreach (var kv in score) if (kv.Value > top) { top = kv.Value; best = kv.Key; }
            return best;
        }

        private static void Add(Dictionary<int, float> score, int bone, float weight) { float v; if (weight > 0f) { score.TryGetValue(bone, out v); score[bone] = v + weight; } }

        private void Fill(Vector2 a, Vector2 b, Vector2 c, byte value)
        {
            a *= MaskSize; b *= MaskSize; c *= MaskSize;
            float area = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
            if (Mathf.Abs(area) < 1e-6f) return;
            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)))), maxX = Mathf.Min(MaskSize - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)))), maxY = Mathf.Min(MaskSize - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float w0 = ((b.x - px) * (c.y - py) - (c.x - px) * (b.y - py)) / area, w1 = ((c.x - px) * (a.y - py) - (a.x - px) * (c.y - py)) / area;
                    if (w0 >= -0.01f && w1 >= -0.01f && 1f - w0 - w1 >= -0.01f) _map[y * MaskSize + x] = value;
                }
        }

        // ------------------------------------------------------------ dirt

        /// <summary>Reads the dirt images of the game. False when it is not possible.</summary>
        public bool Measure()
        {
            if (_evaluation == null)
            {
                Shader shader = Shader.Find("CleaningEvaluateBlit");
                if (shader == null) return false;
                _evaluation = new Material(shader) { name = "DnW Archipelago" };
                _target = new RenderTexture(MaskSize, MaskSize, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                _read = new Texture2D(MaskSize, MaskSize, TextureFormat.RGBA32, false, true);
            }
            Skin.GetPropertyBlock(_block);
            _evaluation.SetTexture(CleaningMask, OrBlack(_block.GetTexture(CleaningMask)));
            _evaluation.SetTexture(RinsingMask, OrBlack(_block.GetTexture(RinsingMask)));
            Material material = Skin.sharedMaterial;
            _evaluation.SetTexture(DirtyMap, OrBlack(material != null && material.HasProperty(DirtyMap) ? material.GetTexture(DirtyMap) : null));
            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(Texture2D.whiteTexture, _target, _evaluation);
            RenderTexture.active = _target;
            _read.ReadPixels(new Rect(0, 0, MaskSize, MaskSize), 0, 0, false);
            RenderTexture.active = previous;
            Color32[] px = _read.GetPixels32();
            Array.Clear(Dirty, 0, Dirty.Length); Array.Clear(Cleaned, 0, Cleaned.Length);
            for (int i = 0; i < px.Length; i++)
            {
                if (_map[i] == 0 || px[i].b <= 10) continue;
                int z = _map[i] - 1;
                Dirty[z]++;
                if (px[i].b - px[i].r <= 10) Cleaned[z]++;
            }
            return true;
        }

        // ------------------------------------------------------------ locked zones

        private static Material _paint;
        private Mesh _lockedMesh;
        private Zone _lockedZones;
        private bool _turned, _checked;
        private Color _noRinse;
        /// <summary>Text for the log, after the first use.</summary>
        public string KeepInfo = "";
        /// <summary>True when the images of the game cannot be painted. Then the sponge can wash over the edge of a locked zone.</summary>
        public bool KeepFailed;

        /// <summary>The soap of the game also paints around the point that the sponge touches. This gives the texels of the locked zones
        /// their first state back: dirty, with no soap. The texels are the same as the ones that Measure counts.</summary>
        public void KeepDirty(Zone locked)
        {
            if (KeepFailed || locked == Zone.None) return;
            Skin.GetPropertyBlock(_block);
            var clean = _block.GetTexture(CleaningMask) as RenderTexture;
            var rinse = _block.GetTexture(RinsingMask) as RenderTexture;
            if (clean == null) return;      // no soap yet
            if (_paint == null)
            {
                Shader shader = Shader.Find("Hidden/Internal-Colored");
                if (shader == null) { KeepFailed = true; KeepInfo = "shader not found"; return; }
                _paint = new Material(shader) { name = "DnW Archipelago" };
                _paint.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                _paint.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                _paint.SetInt("_Cull", 0); _paint.SetInt("_ZWrite", 0);
                _paint.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
            }
            if (_lockedMesh == null || locked != _lockedZones) { _lockedZones = locked; BuildLocked(); _checked = false; }
            if (!_checked && !CheckPaint(rinse)) return;
            Paint(clean, Color.clear);
            if (rinse != null) Paint(rinse, _noRinse);
        }

        private bool IsLocked(int texel) { return _map[texel] != 0 && (ToZone((BodyZone)(_map[texel] - 1)) & _lockedZones) != 0; }

        // One flat box for each row of texels of the locked zones.
        private void BuildLocked()
        {
            var points = new List<Vector3>();
            for (int y = 0; y < MaskSize; y++)
                for (int x = 0; x < MaskSize; x++)
                {
                    if (!IsLocked(y * MaskSize + x)) continue;
                    int from = x;
                    while (x < MaskSize && IsLocked(y * MaskSize + x)) x++;
                    float x0 = (float)from / MaskSize, x1 = (float)x / MaskSize, y0 = (float)y / MaskSize, y1 = (y + 1f) / MaskSize;
                    if (_turned) { y0 = 1f - y0; y1 = 1f - y1; }
                    points.Add(new Vector3(x0, y0, 0)); points.Add(new Vector3(x1, y0, 0)); points.Add(new Vector3(x1, y1, 0)); points.Add(new Vector3(x0, y1, 0));
                }
            if (_lockedMesh == null) _lockedMesh = new Mesh { name = "DnW Archipelago", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            _lockedMesh.Clear();
            _lockedMesh.vertices = points.ToArray();
            _lockedMesh.colors32 = Enumerable.Repeat(new Color32(255, 255, 255, 255), points.Count).ToArray();
            _lockedMesh.SetIndices(Enumerable.Range(0, points.Count).ToArray(), MeshTopology.Quads, 0);
        }

        // Paints a test image first and compares it with the map. So the mod never paints the wrong part of the body.
        private bool CheckPaint(RenderTexture rinse)
        {
            _checked = true;
            var test = new RenderTexture(MaskSize, MaskSize, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var read = new Texture2D(MaskSize, MaskSize, TextureFormat.RGBA32, false, true);
            RenderTexture previous = RenderTexture.active;
            int wrong = 0, total = 0;
            for (int n = 0; n < 2; n++)
            {
                RenderTexture.active = test;
                GL.Clear(false, true, Color.clear);
                Paint(test, Color.white);
                Color32[] px = ReadBack(test, read);
                wrong = 0; total = 0;
                for (int i = 0; i < px.Length; i++) { bool want = IsLocked(i); if (want) total++; if (want != px[i].r > 127) wrong++; }
                if (wrong * 20 <= total) break;
                if (n == 0) { _turned = !_turned; BuildLocked(); }
            }
            KeepFailed = wrong * 20 > total;
            if (rinse != null)
            {
                // The first state of the soap image = the value that most of the skin has now, just after the first touch of the sponge.
                Graphics.Blit(rinse, test);
                Color32[] px = ReadBack(test, read);
                var counts = new Dictionary<int, int>();
                int best = 0, top = 0;
                for (int i = 0; i < px.Length; i++)
                {
                    if (!IsLocked(i)) continue;
                    int k = px[i].r | px[i].g << 8 | px[i].b << 16 | px[i].a << 24, c;
                    counts.TryGetValue(k, out c); counts[k] = ++c;
                    if (c > top) { top = c; best = k; }
                }
                _noRinse = new Color32((byte)best, (byte)(best >> 8), (byte)(best >> 16), (byte)(best >> 24));
            }
            RenderTexture.active = previous;
            UnityEngine.Object.Destroy(test); UnityEngine.Object.Destroy(read);
            KeepInfo = _lockedZones + ", " + total + " texels, " + wrong + " wrong" + (_turned ? ", turned" : "") + ", soap image " + _noRinse;
            return !KeepFailed;
        }

        private static Color32[] ReadBack(RenderTexture from, Texture2D to)
        {
            RenderTexture.active = from;
            to.ReadPixels(new Rect(0, 0, MaskSize, MaskSize), 0, 0, false);
            return to.GetPixels32();
        }

        private void Paint(RenderTexture target, Color color)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            GL.PushMatrix(); GL.LoadOrtho();
            _paint.SetColor("_Color", color);
            _paint.SetPass(0);
            Graphics.DrawMeshNow(_lockedMesh, Matrix4x4.identity);
            GL.PopMatrix();
            RenderTexture.active = previous;
            if (target.useMipMap && !target.autoGenerateMips) target.GenerateMips();
        }

        private static Texture OrBlack(Texture t) { return t != null ? t : Texture2D.blackTexture; }

        // ------------------------------------------------------------ points

        public Transform NearestBone(Vector3 point, float limit = float.MaxValue)
        {
            Transform best = null; float distance = limit < 1e6f ? limit * limit : limit;
            foreach (Transform b in Skin.bones)
            {
                if (b == null) continue;
                float d = (b.position - point).sqrMagnitude;
                if (d < distance) { distance = d; best = b; }
            }
            return best;
        }

        /// <summary>Zone of a point = zone of the nearest skin vertex, else of the nearest bone.</summary>
        public BodyZone ZoneAt(Vector3 point)
        {
            if (Time.unscaledTime - _bakedAt > 0.03f) Bake();
            int cx = Mathf.FloorToInt(point.x / Cell), cy = Mathf.FloorToInt(point.y / Cell), cz = Mathf.FloorToInt(point.z / Cell);
            int best = -1; float distance = float.MaxValue;
            for (int x = -2; x <= 2; x++) for (int y = -2; y <= 2; y++) for (int z = -2; z <= 2; z++)
            {
                List<int> list;
                if (!_cells.TryGetValue(Key(cx + x, cy + y, cz + z), out list)) continue;
                foreach (int i in list) { float d = (_vertices[i] - point).sqrMagnitude; if (d < distance) { distance = d; best = i; } }
            }
            if (best >= 0) return (BodyZone)_vertexZone[best];
            Transform bone = NearestBone(point);
            return bone != null ? ZoneOfBone(bone.name) : BodyZone.Other;
        }

        /// <summary>All the zones of the skin at less than 12 cm of a point.</summary>
        public Zone ZonesNear(Vector3 point)
        {
            if (Time.unscaledTime - _bakedAt > 0.03f) Bake();
            int cx = Mathf.FloorToInt(point.x / Cell), cy = Mathf.FloorToInt(point.y / Cell), cz = Mathf.FloorToInt(point.z / Cell);
            Zone near = Zone.None;
            for (int x = -2; x <= 2; x++) for (int y = -2; y <= 2; y++) for (int z = -2; z <= 2; z++)
            {
                List<int> list;
                if (!_cells.TryGetValue(Key(cx + x, cy + y, cz + z), out list)) continue;
                foreach (int i in list) if ((_vertices[i] - point).sqrMagnitude < 0.12f * 0.12f) near |= _vertexEdge[i];
            }
            return near;
        }

        private void Bake()
        {
            _bakedAt = Time.unscaledTime;
            Skin.BakeMesh(_baked, true);
            Transform t = Skin.transform;
            Matrix4x4 world = Matrix4x4.TRS(t.position, t.rotation, Vector3.one);
            _vertices = _baked.vertices;
            _cells.Clear();
            for (int i = 0; i < _vertices.Length; i++)
            {
                Vector3 v = _vertices[i] = world.MultiplyPoint3x4(_vertices[i]);
                long k = Key(Mathf.FloorToInt(v.x / Cell), Mathf.FloorToInt(v.y / Cell), Mathf.FloorToInt(v.z / Cell));
                List<int> list;
                if (!_cells.TryGetValue(k, out list)) _cells[k] = list = new List<int>();
                list.Add(i);
            }
        }

        private static long Key(int x, int y, int z) { return ((x & 0x1FFFFFL) << 42) | ((y & 0x1FFFFFL) << 21) | (z & 0x1FFFFFL); }
    }
}
