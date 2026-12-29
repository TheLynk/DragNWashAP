// DnW AP Probe: test mod for the Drag'n Wash Archipelago project.
// Up to 0.1.18 it only read the game (plus F10/F11 on request).
// From 0.2.0 it also has WRITE TESTS (WriteTests.cs): each test is off until its key is pressed.
//
// It shows on screen and writes to probe-log.txt:
//  - the level, the dragon, its state and the game's own clean percentage;
//  - the clean percentage of each body zone (from the game's dirt images and the bones);
//  - the body part under the crosshair, and the part clicked with the left button;
//  - the dragon's animations (to recognise poses: paw, tail, back, head, heart);
//  - the values of the game objects whose names match the watch list (bucket, sponge...).
// Once per game version it writes game-types.txt: the game's classes and their members.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using DnWModLoader;
using DnWModLoader.Config;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DnWAPProbe
{
    public sealed partial class ProbeMod : Mod
    {
        private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        private const int MaskSize = 256;

        private ConfigEntry<bool> _show;
        private ConfigEntry<string> _toggleKey, _snapshotKey, _watch;
        private ConfigEntry<int> _fontSize;
        private ConfigEntry<bool> _allAnims;
        private ConfigEntry<string> _vfxIgnore;
        private ConfigEntry<string> _cleanKey;
        private ConfigEntry<bool> _runInBackground;
        private ConfigEntry<string> _jumpKey;
        private ConfigEntry<int> _jumpLevel;
        private ConfigEntry<string> _presetFlags;
        private float _jumpArmedUntil;

        // Jump to a level on a new save: press twice within 3 s. Sets story flags, then WalkNWashSceneState.SetLevel(index).
        private void JumpPressed()
        {
            if (Time.unscaledTime > _jumpArmedUntil)
            {
                _jumpArmedUntil = Time.unscaledTime + 3f;
                Log("Jump: press " + _jumpKey.Value + " again within 3 s to go to level " + _jumpLevel.Value + " (changes the save)");
                return;
            }
            _jumpArmedUntil = 0f;
            try
            {
                if (_stateType == null) { Log("Jump: WalkNWashSceneState not found"); return; }
                MethodInfo setFlag = _stateType.GetMethod("SetFlag", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(string), typeof(bool) }, null);
                int n = 0;
                foreach (var f in (_presetFlags.Value ?? "").Split(','))
                {
                    string id = f.Trim();
                    if (id.Length == 0 || setFlag == null) continue;
                    setFlag.Invoke(null, new object[] { id, true });
                    n++;
                }
                Log("Jump: " + n + " flag(s) set: " + _presetFlags.Value);
                MethodInfo setLevel = _stateType.GetMethod("SetLevel", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(int) }, null);
                if (setLevel == null) { Log("Jump: SetLevel not found"); return; }
                int index = Mathf.Clamp(_jumpLevel.Value, 2, 15) - 1;
                // SetLevel alone keeps the current dragon (seen in 0.1.15). So set the level before, then skip it: the game loads the target level.
                setLevel.Invoke(null, new object[] { index - 1 });
                MethodInfo skip = _stateType.GetMethod("SkipLevel", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                if (skip == null) { Log("Jump: SkipLevel not found, only SetLevel(" + (index - 1) + ") done"); return; }
                AllowNextLevel(); // test 2 must not block our own jump
                skip.Invoke(null, null);
                Log("Jump: SetLevel(" + (index - 1) + ") then SkipLevel() called, target level " + (index + 1));
            }
            catch (Exception e) { Log("Jump: failed (" + (e.InnerException != null ? e.InnerException.Message : e.Message) + ")"); }
        }

        // Instant clean: calls the game's own debug cheat (InstantCleanDragonCheat.OnClicked). This changes the game.
        private void InstantClean()
        {
            try
            {
                Type t = Type.GetType("InstantCleanDragonCheat, Assembly-CSharp");
                if (t == null) { Log("Instant clean: cheat class not found"); return; }
                var all = Resources.FindObjectsOfTypeAll(t);
                Log("Instant clean: " + all.Length + " cheat object(s) found");
                MethodInfo click = t.GetMethod("OnClicked", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                foreach (var o in all)
                {
                    var c = o as Component;
                    if (c == null || !c.gameObject.scene.IsValid()) continue; // skip prefabs not in the scene
                    click.Invoke(o, null);
                    Log("Instant clean: done with " + PathOf(c.transform));
                    return;
                }
                Log("Instant clean: no cheat object in this scene, trying WalkNWashSceneState.SparkleClean()");
                MethodInfo sparkle = _stateType != null ? _stateType.GetMethod("SparkleClean", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) : null;
                if (sparkle == null) { Log("Instant clean: SparkleClean not found"); return; }
                sparkle.Invoke(null, null);
                Log("Instant clean: SparkleClean called");
            }
            catch (Exception e) { Log("Instant clean: failed (" + (e.InnerException != null ? e.InnerException.Message : e.Message) + ")"); }
        }
        private string _lastMainAnims = "";

        private string _logPath;
        private readonly List<string> _recent = new List<string>();

        // Game types, read by reflection so a game update cannot break the build.
        private Type _stateType, _flowType;
        private FieldInfo _stateInstance, _currentLevel, _levelFlow;
        private MethodInfo _cleanPercentage, _dragonState, _activeDragon, _dragonOf, _weatherOf;
        private bool _typesDumped;

        // Live values
        private string _zonesCompact = "";
        private readonly Dictionary<int, bool> _particles = new Dictionary<int, bool>();
        private readonly Dictionary<string, float> _particleSeen = new Dictionary<string, float>();
        private readonly Dictionary<string, int> _floatChanges = new Dictionary<string, int>();
        private string _header = "", _zonesText = "", _aimText = "", _animText = "", _watchText = "";
        private int _lastLevel = -2;
        private string _lastDragonState, _lastAnims = "";
        private int _lastCleanStep = -1;
        private float _nextMask, _nextWatch;
        private readonly Dictionary<string, string> _watchValues = new Dictionary<string, string>();

        // Dirt images and bone zones
        private SkinnedMeshRenderer _body;
        private Material _evaluation;
        private RenderTexture _maskTarget;
        private Texture2D _maskRead;
        private byte[] _zoneMap;            // zone of each texel, for the current body
        private Mesh _zoneMesh;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private static readonly int CleaningMask = Shader.PropertyToID("_CleaningMask");
        private static readonly int RinsingMask = Shader.PropertyToID("_RinsingMask");
        private static readonly int DirtyMap = Shader.PropertyToID("_DirtyMap");

        private static readonly string[] ZoneNames =
        {
            "Autre", "Tete", "Ailes", "Corps", "Queue",
            "Patte avant G", "Patte avant D", "Patte arriere G", "Patte arriere D", "Patte (cote ?)", "Intime"
        };

        public override void OnInitialize()
        {
            _show = Config.Bind("Probe", "Show", true, "Show the probe on screen.");
            _toggleKey = Config.Bind("Probe", "ToggleKey", "f8", "Key that shows or hides the probe (Input System name, for example f8).");
            _snapshotKey = Config.Bind("Probe", "SnapshotKey", "f9", "Key that writes all current values to probe-log.txt.");
            _cleanKey = Config.Bind("Probe", "InstantCleanKey", "f10", "Key that cleans the dragon at once, with the game's own cheat (InstantCleanDragonCheat). Changes the game. Empty = off.");
            _jumpKey = Config.Bind("Probe", "JumpKey", "f11", "Press twice: set PresetFlags, then go to JumpLevel. Changes the save. Use only on a new or copied save. Empty = off.");
            _jumpLevel = Config.Bind("Probe", "JumpLevel", 8, "Level number (1 to 15) for JumpKey.");
            _presetFlags = Config.Bind("Probe", "PresetFlags", "level_1,level_1_complete,has_talked_to_ryan,level_5,level_5_complete,MedkitCompleted,level_6_started,DiscardedShoe", "Story flags set to true before the jump (flags of levels 1 to 7 seen in a full game).");
            _runInBackground = Config.Bind("Probe", "RunInBackground", true, "Keep the game running when its window loses focus.");
            _fontSize = Config.Bind("Probe", "FontSize", 14, "Text size on screen.");
            _vfxIgnore = Config.Bind("Probe", "IgnoreEffects", "water_drip,RainSplatter,RainDrips,dust_lights,dust motes,smoke_stack,SmokePuffs", "Visual effects not written to the log (ambient effects).");
            _allAnims = Config.Bind("Probe", "LogAllAnimations", false, "Log every animation change (big log). Off: log only changes of the main and reaction layers.");
            _watch = Config.Bind("Probe", "WatchWords",
                "Bucket,Sponge,Soap,Spray,Hose,Water,Gate,Jukebox,Crate,Mount,Debris,Stick,Wound,Bandage,Progress,Basket,Boot,Trash,Heart,Love,Footstool,Ladder,Performance,Flinch,Emote,Done",
                "Game classes whose name contains one of these words are shown, with their values.");
            _logPath = System.IO.Path.Combine(Directory ?? ".", "probe-log.txt");
            // New log at each game start. The previous one is kept once, as probe-log-previous.txt.
            try
            {
                string previous = System.IO.Path.Combine(Directory ?? ".", "probe-log-previous.txt");
                if (File.Exists(previous)) File.Delete(previous);
                if (File.Exists(_logPath)) File.Move(_logPath, previous);
            }
            catch { }
            Log("=== Probe 0.2.12 started " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + ", Unity " + Application.unityVersion + ", game " + Application.version);
            InitWriteTests();
            InitMenu();
            Logger.Info("DnW AP Probe ready. Log: " + _logPath);
        }

        public override void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Log("Scene loaded: " + scene.name + " (" + mode + ")");
            _body = null;
            _zoneMap = null;
            if (!_typesDumped) DumpGameTypes();
            WriteTestsSceneLoaded(scene);
        }

        public override void OnUpdate()
        {
            try
            {
                if (KeyPressed(_toggleKey.Value)) _show.Value = !_show.Value;
                if (KeyPressed(_snapshotKey.Value)) Snapshot();
                if (_runInBackground.Value && !Application.runInBackground) { Application.runInBackground = true; Log("Run in background: on"); }
                if (!string.IsNullOrEmpty(_cleanKey.Value) && KeyPressed(_cleanKey.Value)) InstantClean();
                if (!string.IsNullOrEmpty(_jumpKey.Value) && KeyPressed(_jumpKey.Value)) JumpPressed();
                LookUpTypes();
                ReadLevel();
                ReadBody();
                ReadAim();
                ReadAnimations();
                if (Time.unscaledTime >= _nextWatch) { _nextWatch = Time.unscaledTime + 1f; ReadWatched(); ReadParticles(); ReadEvaluator(); }
                ReadGameSignals();
                UpdateWriteTests();
                UpdateMenu();
            }
            catch (Exception e)
            {
                Logger.Warning("Probe: " + e.Message);
            }
        }

        public override void OnGUI()
        {
            DrawMenu();
            if (!_show.Value) return;
            var style = new GUIStyle(GUI.skin.label) { fontSize = _fontSize.Value, richText = false, wordWrap = false };
            string text = "DnW AP Probe 0.2.12  [" + _toggleKey.Value.ToUpperInvariant() + "] masquer  [" + _snapshotKey.Value.ToUpperInvariant() + "] copie dans le log\n"
                + WriteTestsLine() + "\n" + _header + "\n" + _zonesText + "\n" + _aimText + "\n" + _animText + "\n" + _watchText
                + "\nDerniers evenements :\n" + string.Join("\n", _recent.ToArray());
            Vector2 size = style.CalcSize(new GUIContent(text));
            var rect = new Rect(10, 10, Mathf.Min(size.x + 16, Screen.width * 0.6f), Mathf.Min(size.y + 12, Screen.height - 20));
            Color old = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.7f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
            GUI.Label(new Rect(rect.x + 8, rect.y + 6, rect.width - 12, rect.height - 8), text, style);
        }

        public override void OnApplicationQuit()
        {
            Log("=== Probe stopped");
        }

        // ---------------------------------------------------------------- level

        private void LookUpTypes()
        {
            if (_stateType != null) return;
            _stateType = Type.GetType("WalkNWashSceneState, Assembly-CSharp");
            _flowType = Type.GetType("LevelFlow, Assembly-CSharp");
            if (_stateType == null) return;
            _stateInstance = _stateType.GetField("instance", Any);
            _currentLevel = _stateType.GetField("currentLevel", Any);
            _levelFlow = _stateType.GetField("levelFlow", Any);
            _cleanPercentage = _stateType.GetMethod("GetCleanPercentage", Any, null, Type.EmptyTypes, null);
            _dragonState = _stateType.GetMethod("GetDragonState", Any, null, Type.EmptyTypes, null);
            _activeDragon = _stateType.GetMethods(Any).FirstOrDefault(m => m.Name == "TryGetActiveDragon" && m.GetParameters().Length == 1);
            if (_flowType != null)
            {
                _dragonOf = _flowType.GetMethod("GetDragonDescriptor", Any, null, new[] { typeof(int) }, null);
                _weatherOf = _flowType.GetMethod("GetWeatherState", Any, null, new[] { typeof(int) }, null);
            }
        }

        private object State
        {
            get
            {
                object s = _stateInstance != null ? _stateInstance.GetValue(null) : null;
                var o = s as UnityEngine.Object;
                return (s == null || (o != null && o == null)) ? null : s;
            }
        }

        private void ReadLevel()
        {
            object state = State;
            if (state == null)
            {
                _header = "Scene : " + SceneManager.GetActiveScene().name + " (aucun niveau)";
                if (_lastLevel != -1) { _lastLevel = -1; }
                return;
            }
            int level = _currentLevel != null && _currentLevel.GetValue(state) is int n ? n : -1;
            object flow = _levelFlow != null ? _levelFlow.GetValue(state) : null;
            var dragonAsset = Call(_dragonOf, flow, level) as UnityEngine.Object;
            string dragon = dragonAsset != null ? dragonAsset.name : "?";
            string weather = Convert.ToString(Call(_weatherOf, flow, level), CultureInfo.InvariantCulture);
            string dragonState = Convert.ToString(Call(_dragonState, null), CultureInfo.InvariantCulture);
            float clean = Call(_cleanPercentage, null) is float f ? f : -1f;

            _header = "Niveau " + (level + 1) + " : " + dragon + ", meteo " + weather + ", etat " + dragonState
                + (clean >= 0 ? ", PROPRE (jeu) " + (clean * 100f).ToString("0.0", CultureInfo.InvariantCulture) + " %" : "");

            if (level != _lastLevel) { _lastLevel = level; Log("Level " + (level + 1) + " (" + dragon + ", " + weather + ")"); _lastCleanStep = -1; DumpLevelFlow(flow); LogAllFlags(); }
            if (dragonState != _lastDragonState)
            {
                _lastDragonState = dragonState;
                Log("Dragon state: " + dragonState + (_zonesCompact.Length > 0 ? " | zones " + _zonesCompact : ""));
                if (dragonState == "WaitingOnExitButton" || dragonState == "WalkingToExit") Snapshot();
            }
            if (clean >= 0)
            {
                int step = Mathf.FloorToInt(clean * 20f); // every 5 %
                if (step != _lastCleanStep)
                {
                    _lastCleanStep = step;
                    Log("Game clean bar: " + (clean * 100f).ToString("0.0", CultureInfo.InvariantCulture) + " %" + (_zonesCompact.Length > 0 ? " | zones " + _zonesCompact : ""));
                }
            }
        }

        // ---------------------------------------------------------------- body and zones

        private SkinnedMeshRenderer FindBody()
        {
            if (_activeDragon != null)
            {
                var args = new object[1];
                object ok = Call(_activeDragon, null, args);
                if (ok is bool b && b && args[0] != null)
                {
                    object skin = Member(args[0], "skin");
                    var renderer = skin as SkinnedMeshRenderer;
                    if (renderer != null) return renderer;
                }
            }
            return null;
        }

        private void ReadBody()
        {
            var body = FindBody();
            if (body != _body)
            {
                _body = body;
                _zoneMap = null;
                if (body != null) Log("Dragon body: " + body.name + ", " + body.bones.Length + " bones");
            }
            if (_body == null) { _zonesText = "Zones : pas de dragon a laver"; return; }
            if (_zoneMap == null || _zoneMesh != _body.sharedMesh) BuildZoneMap(_body);
            if (Time.unscaledTime < _nextMask) return;
            _nextMask = Time.unscaledTime + 0.5f;
            MeasureZones(_body);
        }

        // Each texel of the dirt images gets the zone of the bone that moves it most.
        private void BuildZoneMap(SkinnedMeshRenderer body)
        {
            _zoneMesh = body.sharedMesh;
            _zoneMap = new byte[MaskSize * MaskSize];
            Mesh mesh = _zoneMesh;
            Vector2[] uv = mesh.uv;
            BoneWeight[] weights = mesh.boneWeights;
            int[] tris = mesh.triangles;
            Transform[] bones = body.bones;
            if (uv.Length != mesh.vertexCount || weights.Length != mesh.vertexCount) { Log("Zone map: the mesh has no UVs or no bone weights."); return; }

            var boneZone = new byte[bones.Length];
            var sb = new StringBuilder("Bones of " + body.name + " (index, name, zone):");
            for (int i = 0; i < bones.Length; i++)
            {
                boneZone[i] = bones[i] != null ? Zone(bones[i].name) : (byte)0;
                sb.Append("\n  ").Append(i).Append(' ').Append(bones[i] != null ? bones[i].name : "null").Append(" -> ").Append(ZoneNames[boneZone[i]]);
            }
            Log(sb.ToString());

            for (int t = 0; t + 2 < tris.Length; t += 3)
            {
                int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                int bone = MainBone(weights[a], weights[b], weights[c]);
                byte zone = bone >= 0 && bone < boneZone.Length ? boneZone[bone] : (byte)0;
                Fill(uv[a], uv[b], uv[c], (byte)(zone + 1)); // 0 = no texel
            }
        }

        private static int MainBone(BoneWeight a, BoneWeight b, BoneWeight c)
        {
            var score = new Dictionary<int, float>();
            foreach (var w in new[] { a, b, c })
            {
                Add(score, w.boneIndex0, w.weight0); Add(score, w.boneIndex1, w.weight1);
                Add(score, w.boneIndex2, w.weight2); Add(score, w.boneIndex3, w.weight3);
            }
            int best = -1; float top = -1;
            foreach (var kv in score) if (kv.Value > top) { top = kv.Value; best = kv.Key; }
            return best;
        }

        private static void Add(Dictionary<int, float> score, int bone, float weight)
        {
            if (weight <= 0) return;
            float v; score.TryGetValue(bone, out v); score[bone] = v + weight;
        }

        private void Fill(Vector2 a, Vector2 b, Vector2 c, byte value)
        {
            a *= MaskSize; b *= MaskSize; c *= MaskSize;
            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))));
            int maxX = Mathf.Min(MaskSize - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))));
            int maxY = Mathf.Min(MaskSize - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
            float area = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
            if (Mathf.Abs(area) < 1e-6f) return;
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float w0 = ((b.x - p.x) * (c.y - p.y) - (c.x - p.x) * (b.y - p.y)) / area;
                    float w1 = ((c.x - p.x) * (a.y - p.y) - (a.x - p.x) * (c.y - p.y)) / area;
                    float w2 = 1f - w0 - w1;
                    if (w0 >= -0.01f && w1 >= -0.01f && w2 >= -0.01f) _zoneMap[y * MaskSize + x] = value;
                }
        }

        // Zone from a bone name. Guesses only: the log lists every bone so the rules can be corrected.
        private static byte Zone(string name)
        {
            string n = name.ToLowerInvariant();
            // Intimate: Conrad has Dick/Balls bones; Ryan's sheath is c_tail_00_dupli_001 and its spline_twist chain ("boner trigger").
            if (Has(n, "penis", "dick", "cock", "ball", "testic", "sheath", "knot", "genital", "scrot", "spline_twist", "tail_00_dupli")) return 10;
            // Ryan only: side bones next to his sheath, probably his balls (c_tail_00/01 .l/.r).
            if ((n.StartsWith("c_tail_00.") || n.StartsWith("c_tail_01.")) && (n.EndsWith(".l") || n.EndsWith(".r"))) return 10;
            if (Has(n, "s-neck")) return 1;                 // Alexander's neck, even "s-neck_tail"
            if (Has(n, "backfin", "groin")) return 3;        // Alexander's back fins and belly
            if (Has(n, "tail", "c_spline", "c_fin")) return 4;
            if (Has(n, "wing")) return 2;
            if (Has(n, "bot_bend")) return 3; // buttocks
            bool toe = Has(n, "toe");
            // Conrad's front legs are named like back legs with "_dupli_001".
            bool dupliLeg = Has(n, "dupli") && Has(n, "thigh", "leg", "foot", "toe");
            bool front = dupliLeg || (!toe && Has(n, "arm", "hand", "finger", "thumb", "index", "pinky", "middle", "ring", "shoulder", "clavicle", "elbow", "wrist"));
            bool back = !dupliLeg && (toe || Has(n, "leg", "thigh", "calf", "shin", "foot", "knee", "ankle", "hind"));
            if (front || back)
            {
                int side = Side(name);
                if (side == 0) return 9;
                return front ? (byte)(side < 0 ? 5 : 6) : (byte)(side < 0 ? 7 : 8);
            }
            if (Has(n, "head", "neck", "jaw", "eye", "c_ear", "horn", "tong", "snout", "mouth", "brow", "lip", "nose", "teeth", "cheek", "chin", "skull")) return 1;
            if (Has(n, "spine", "chest", "belly", "hip", "pelvis", "stomach", "torso", "root", "body", "breast", "rib", "butt")) return 3;
            return 0;
        }

        private static bool Has(string n, params string[] words) { foreach (var w in words) if (n.Contains(w)) return true; return false; }

        // -1 = left, 1 = right, 0 = unknown
        private static int Side(string name)
        {
            var tokens = new List<string>();
            var current = new StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                char ch = name[i];
                bool boundary = !char.IsLetterOrDigit(ch) || (char.IsUpper(ch) && i > 0 && char.IsLower(name[i - 1]));
                if (boundary && current.Length > 0) { tokens.Add(current.ToString().ToLowerInvariant()); current.Length = 0; }
                if (char.IsLetterOrDigit(ch)) current.Append(ch);
            }
            if (current.Length > 0) tokens.Add(current.ToString().ToLowerInvariant());
            foreach (var t in tokens) { if (t == "l" || t == "left") return -1; if (t == "r" || t == "right") return 1; }
            return 0;
        }

        private void MeasureZones(SkinnedMeshRenderer body)
        {
            if (_evaluation == null)
            {
                Shader shader = Shader.Find("CleaningEvaluateBlit");
                if (shader == null) { _zonesText = "Zones : shader CleaningEvaluateBlit introuvable"; return; }
                _evaluation = new Material(shader) { name = "DnW AP Probe evaluation" };
                _maskTarget = new RenderTexture(MaskSize, MaskSize, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                _maskRead = new Texture2D(MaskSize, MaskSize, TextureFormat.RGBA32, false, true);
            }
            body.GetPropertyBlock(_block);
            _evaluation.SetTexture(CleaningMask, OrBlack(_block.GetTexture(CleaningMask)));
            _evaluation.SetTexture(RinsingMask, OrBlack(_block.GetTexture(RinsingMask)));
            Material material = body.sharedMaterial;
            _evaluation.SetTexture(DirtyMap, OrBlack(material != null && material.HasProperty(DirtyMap) ? material.GetTexture(DirtyMap) : null));
            Graphics.Blit(Texture2D.whiteTexture, _maskTarget, _evaluation);

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = _maskTarget;
            _maskRead.ReadPixels(new Rect(0, 0, MaskSize, MaskSize), 0, 0, false);
            RenderTexture.active = previous;
            Color32[] px = _maskRead.GetPixels32();

            int zones = ZoneNames.Length;
            var dirty = new int[zones]; var cleaned = new int[zones]; var soap = new int[zones];
            int allDirty = 0, allClean = 0, allSoap = 0, outside = 0;
            for (int i = 0; i < px.Length; i++)
            {
                int clean = px[i].r, soapy = px[i].g, dirt = px[i].b;
                int z = _zoneMap != null ? _zoneMap[i] - 1 : 0;
                if (z < 0) { if (dirt > 10) outside++; continue; }
                if (soapy > 6) { soap[z]++; allSoap++; }
                if (dirt <= 10) continue;
                dirty[z]++; allDirty++;
                if (dirt - clean <= 10) { cleaned[z]++; allClean++; }
            }
            var sb = new StringBuilder();
            sb.Append("Saleté mesurée (mod) : ").Append(Percent(allClean, allDirty)).Append(" propre, savon sur ").Append(allSoap).Append(" texels");
            for (int z = 0; z < zones; z++)
            {
                if (dirty[z] == 0 && soap[z] == 0) continue;
                sb.Append("\n  ").Append(ZoneNames[z]).Append(" : ").Append(Percent(cleaned[z], dirty[z])).Append(" propre (").Append(dirty[z]).Append(" texels sales), savon ").Append(soap[z]);
            }
            if (outside > 0) sb.Append("\n  (hors carte : ").Append(outside).Append(" texels sales)");
            var compact = new StringBuilder();
            for (int z = 0; z < zones; z++)
                if (dirty[z] > 0) compact.Append(compact.Length > 0 ? ", " : "").Append(ZoneNames[z]).Append(' ').Append(Percent(cleaned[z], dirty[z]).Replace(" %", "%"));
            _zonesCompact = compact.ToString();
            _zonesText = sb.ToString();
        }

        private static string Percent(int part, int total)
        {
            return total == 0 ? "-" : (100.0 * part / total).ToString("0.0", CultureInfo.InvariantCulture) + " %";
        }

        private static Texture OrBlack(Texture t) { return t != null ? t : Texture2D.blackTexture; }

        // ---------------------------------------------------------------- aim and touch

        private void ReadAim()
        {
            Camera cam = Camera.main;
            if (cam == null) { _aimText = "Visé : pas de caméra"; return; }
            Ray ray = cam.ScreenPointToRay(new Vector3(Screen.width / 2f, Screen.height / 2f, 0));
            RaycastHit hit = default(RaycastHit);
            bool found = false;
            foreach (RaycastHit h in Physics.RaycastAll(ray, 10f, ~0, QueryTriggerInteraction.Collide).OrderBy(x => x.distance))
            {
                if (IsPlayer(h.collider.transform)) continue;
                hit = h; found = true; break;
            }
            _aimZone = 0;
            if (!found) { _aimText = "Visé : rien"; if (MousePressed("leftButton")) Log("Left click on: nothing"); return; }
            string bone = NearestBone(hit.point, out byte zone);
            _aimZone = bone != null ? zone : (byte)0;
            string what = PathOf(hit.collider.transform) + (bone != null ? " | os " + bone + " -> " + ZoneNames[zone] + Side(hit.point, zone) : "");
            _aimText = "Visé : " + what;
            if (MousePressed("leftButton"))
            {
                Log("Left click on: " + what);
                if (what.IndexOf("Discard", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    var names = new List<string>();
                    for (Transform t = hit.collider.transform; t != null; t = t.parent)
                        foreach (var comp in t.GetComponents<Component>()) if (comp != null && !(comp is Transform)) names.Add(t.name + ":" + comp.GetType().Name);
                    Log("Components of the bin: " + string.Join(", ", names.ToArray()));
                }
            }
        }

        private string NearestBone(Vector3 point, out byte zone)
        {
            zone = 0;
            if (_body == null) return null;
            Transform best = null; float distance = 0.5f; // metres
            foreach (Transform b in _body.bones)
            {
                if (b == null) continue;
                float d = Vector3.Distance(b.position, point);
                if (d < distance) { distance = d; best = b; }
            }
            if (best == null) return null;
            zone = Zone(best.name);
            return best.name;
        }

        // Side of a point for intimate touches: x in the dragon root's local space (sign gives left or right).
        private string Side(Vector3 point, byte zone)
        {
            if (zone != 10 || _body == null) return "";
            Transform r = _body.rootBone != null ? _body.rootBone : _body.transform;
            Vector3 l = r.InverseTransformPoint(point);
            return " | cote x " + l.x.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " y " + l.y.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " z " + l.z.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " (" + r.name + ")" + (l.x < 0 ? " (G?)" : " (D?)");
        }

        private static bool IsPlayer(Transform t)
        {
            for (; t != null; t = t.parent) if (t.name.StartsWith("PlayerCharacter", StringComparison.Ordinal)) return true;
            return false;
        }

        private static string PathOf(Transform t)
        {
            var names = new List<string>();
            for (int i = 0; t != null && i < 3; i++, t = t.parent) names.Add(t.name);
            names.Reverse();
            return string.Join("/", names.ToArray());
        }

        // ---------------------------------------------------------------- animations (poses, heart)

        private void ReadAnimations()
        {
            if (_body == null) { _animText = "Animations : -"; return; }
            Animator animator = _body.GetComponentInParent<Animator>();
            if (animator == null) { _animText = "Animations : pas d'Animator"; return; }
            var parts = new List<string>();
            for (int layer = 0; layer < animator.layerCount; layer++)
            {
                foreach (var info in animator.GetCurrentAnimatorClipInfo(layer))
                    if (info.clip != null && info.weight > 0.1f) parts.Add(animator.GetLayerName(layer) + ":" + info.clip.name);
            }
            string anims = string.Join(", ", parts.ToArray());
            _animText = "Animations : " + (anims.Length > 0 ? anims : "-");
            if (anims != _lastAnims)
            {
                _lastAnims = anims;
                if (_allAnims.Value) Log("Animations: " + anims);
                else
                {
                    // Only the main pose layer and the reaction layers (no blink, breath, expression noise).
                    string main = string.Join(", ", parts.Where(x => x.StartsWith("Base Layer:") || x.StartsWith("Flinches:") || x.StartsWith("BallsClench:")).ToArray());
                    if (main != _lastMainAnims) { _lastMainAnims = main; Log("Animations: " + main); }
                }
            }

            string baseClip = "";
            foreach (var info in animator.GetCurrentAnimatorClipInfo(0)) if (info.clip != null && info.weight > 0.5f) baseClip = info.clip.name;
            string low = baseClip.ToLowerInvariant();
            if (low.Contains("idle") && !low.Contains("rollover")) SavePawHeights();
            if (baseClip != _lastBaseClip)
            {
                _lastBaseClip = baseClip;
                if (low.Contains("lift") || low.Contains("pawraise")) { _poseToCheck = baseClip; _poseCheckAt = Time.unscaledTime + 1.0f; }
            }
            if (_poseToCheck != null && Time.unscaledTime >= _poseCheckAt) { LogRaisedPaw(_poseToCheck); _poseToCheck = null; }
        }

        private string _lastBaseClip = "", _poseToCheck;
        private float _poseCheckAt;
        private readonly Dictionary<Transform, float> _idleHeight = new Dictionary<Transform, float>();

        private void SavePawHeights()
        {
            Transform root = _body.rootBone != null ? _body.rootBone : _body.transform;
            foreach (Transform b in _body.bones)
            {
                if (b == null) continue;
                byte z = Zone(b.name);
                if (z >= 5 && z <= 8) _idleHeight[b] = root.InverseTransformPoint(b.position).y;
            }
        }

        // Logs which paw moved up most since the last idle frame (to check the left/right of the animation names).
        private void LogRaisedPaw(string clip)
        {
            if (_body == null || _idleHeight.Count == 0) { Log("Pose " + clip + ": no idle frame to compare"); return; }
            Transform root = _body.rootBone != null ? _body.rootBone : _body.transform;
            var rise = new float[ZoneNames.Length];
            foreach (var kv in _idleHeight)
            {
                if (kv.Key == null) continue;
                byte z = Zone(kv.Key.name);
                float d = root.InverseTransformPoint(kv.Key.position).y - kv.Value;
                if (d > rise[z]) rise[z] = d;
            }
            var sb = new StringBuilder("Pose " + clip + ": raised paw = ");
            int best = 5;
            for (int z = 5; z <= 8; z++) if (rise[z] > rise[best]) best = z;
            sb.Append(ZoneNames[best]).Append(" (");
            for (int z = 5; z <= 8; z++) sb.Append(z > 5 ? ", " : "").Append(ZoneNames[z]).Append(' ').Append((rise[z] * 100f).ToString("0", CultureInfo.InvariantCulture)).Append(" cm");
            Log(sb.Append(")").ToString());
        }

        // ---------------------------------------------------------------- watched objects

        private void ReadWatched()
        {
            string[] words = (_watch.Value ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(w => w.Trim().ToLowerInvariant()).Where(w => w.Length > 0).ToArray();
            var sb = new StringBuilder("Objets suivis :");
            int lines = 0;
            foreach (MonoBehaviour mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (mb == null) continue;
                Type type = mb.GetType();
                if (type.Assembly.GetName().Name != "Assembly-CSharp") continue;
                string typeName = type.Name.ToLowerInvariant();
                if (!words.Any(w => typeName.Contains(w))) continue;
                var values = new List<string>();
                for (Type t = type; t != null && t != typeof(MonoBehaviour); t = t.BaseType)
                {
                    foreach (FieldInfo f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        Type ft = f.FieldType;
                        if (!(ft.IsPrimitive || ft.IsEnum || ft == typeof(string))) continue;
                        object v; try { v = f.GetValue(mb); } catch { continue; }
                        string s = v is float fl ? fl.ToString("0.###", CultureInfo.InvariantCulture) : Convert.ToString(v, CultureInfo.InvariantCulture);
                        values.Add(f.Name + "=" + s);
                        string key = type.Name + "#" + mb.GetInstanceID() + "." + f.Name;
                        string old;
                        bool known = _watchValues.TryGetValue(key, out old);
                        if (ft == typeof(float) || ft == typeof(double))
                        {
                            double now = Convert.ToDouble(v, CultureInfo.InvariantCulture);
                            double before;
                            if (known && double.TryParse(old, NumberStyles.Float, CultureInfo.InvariantCulture, out before) && Math.Abs(now - before) >= 0.05)
                            {
                                int count; _floatChanges.TryGetValue(key, out count); _floatChanges[key] = ++count;
                                if (count <= 40) Log(type.Name + " (" + mb.name + ")." + f.Name + ": " + old + " -> " + s + (count == 40 ? "  (changes often: no more log)" : ""));
                                _watchValues[key] = s;
                            }
                            else if (!known) _watchValues[key] = s;
                        }
                        else
                        {
                            if (known && old != s) Log(type.Name + " (" + mb.name + ")." + f.Name + ": " + old + " -> " + s);
                            _watchValues[key] = s;
                        }
                    }
                }
                if (lines++ < 12) sb.Append("\n  ").Append(type.Name).Append(" (").Append(mb.name).Append(") ").Append(Short(string.Join(" ", values.ToArray()), 160));
            }
            if (lines > 12) sb.Append("\n  ... et ").Append(lines - 12).Append(" autres (voir F9)");
            _watchText = lines == 0 ? "Objets suivis : aucun" : sb.ToString();
        }

        // ---------------------------------------------------------------- game signals (found in game-types)

        private Type _vfxType;
        private string _barkText = "", _lineKey, _lineKey2, _evalText = "";
        private UnityEngine.Object _libCache, _agentCache;
        private float _nextFind, _nextFind2;
        private int _lastBarStep = -1;
        private double _lastPlap = -1;
        private UnityEngine.Object _hand;

        // Water hits: adds a listener to the game's own splash event (it changes nothing in the game).
        private bool _splashHooked;
        private readonly Dictionary<string, float> _splashSeen = new Dictionary<string, float>();

        private void HookSplash()
        {
            if (_splashHooked) return;
            _splashHooked = true;
            try
            {
                Type spline = Type.GetType("WalkNWashParticleSpline, Assembly-CSharp");
                FieldInfo field = spline != null ? spline.GetField("splashHit", Any) : null;
                if (field == null) { Log("Water hits: event not found"); return; }
                MethodInfo invoke = field.FieldType.GetMethod("Invoke");
                var ps = invoke.GetParameters().Select(x => System.Linq.Expressions.Expression.Parameter(x.ParameterType, x.Name)).ToArray();
                MethodInfo handler = GetType().GetMethod("OnSplash", BindingFlags.Instance | BindingFlags.NonPublic);
                var call = System.Linq.Expressions.Expression.Call(System.Linq.Expressions.Expression.Constant(this), handler,
                    System.Linq.Expressions.Expression.Convert(ps[1], typeof(Collider)), System.Linq.Expressions.Expression.Convert(ps[2], typeof(Vector3)));
                Delegate d = System.Linq.Expressions.Expression.Lambda(field.FieldType, call, ps).Compile();
                field.SetValue(null, Delegate.Combine(field.GetValue(null) as Delegate, d));
                Log("Water hits: listening");
            }
            catch (Exception e) { Log("Water hits: not available (" + e.Message + ")"); }
        }

        // Dialogue: node name from DialogCommands._instance.dialogueRunner (Yarn), and line keys from DialogLineLibrary.dialogLineStartedEvent.
        private bool _lineHooked;
        private string _lastNode = "";
        private float _nextNodeRead;
        private void WatchDialogue()
        {
            if (!_lineHooked)
            {
                _lineHooked = true;
                try
                {
                    Type lib = Type.GetType("DialogLineLibrary, Assembly-CSharp");
                    FieldInfo ev = lib != null ? lib.GetField("dialogLineStartedEvent", Any) : null;
                    if (ev == null) Log("Dialogue lines: event not found");
                    else
                    {
                        MethodInfo invoke = ev.FieldType.GetMethod("Invoke");
                        var ps = invoke.GetParameters().Select(x => System.Linq.Expressions.Expression.Parameter(x.ParameterType, x.Name)).ToArray();
                        MethodInfo handler = GetType().GetMethod("OnDialogLine", BindingFlags.Instance | BindingFlags.NonPublic);
                        var call = System.Linq.Expressions.Expression.Call(System.Linq.Expressions.Expression.Constant(this), handler,
                            System.Linq.Expressions.Expression.Convert(ps[0], typeof(object)));
                        Delegate d = System.Linq.Expressions.Expression.Lambda(ev.FieldType, call, ps).Compile();
                        ev.SetValue(null, Delegate.Combine(ev.GetValue(null) as Delegate, d));
                        Log("Dialogue lines: listening");
                    }
                }
                catch (Exception e) { Log("Dialogue lines: not available (" + e.Message + ")"); }
            }
            if (Time.unscaledTime < _nextNodeRead) return;
            _nextNodeRead = Time.unscaledTime + 0.25f;
            try
            {
                if (_runner == null || (_runner is UnityEngine.Object uo && uo == null))
                {
                    _runner = null;
                    if (_runnerType == null)
                        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                        {
                            Type t = null;
                            try { t = asm.GetTypes().FirstOrDefault(x => x.Name == "DialogueRunner"); } catch { }
                            if (t != null) { _runnerType = t; break; }
                        }
                    if (_runnerType == null) { if (!_runnerDiag) { _runnerDiag = true; Log("Dialogue node: DialogueRunner type not found"); } return; }
                    var found = Resources.FindObjectsOfTypeAll(_runnerType).Where(o => o is Component c && c.gameObject.scene.IsValid()).ToArray();
                    if (found.Length == 0) return;
                    _runner = found[0];
                    if (!_runnerDiag)
                    {
                        _runnerDiag = true;
                        var names = _runnerType.GetProperties(Any).Select(x => x.Name).Concat(_runnerType.GetFields(Any).Select(x => x.Name))
                            .Where(n => n.IndexOf("node", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("running", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("dialogue", StringComparison.OrdinalIgnoreCase) >= 0);
                        Log("Dialogue node: runner " + _runnerType.FullName + " (" + found.Length + " found), members: " + string.Join(", ", names.ToArray()));
                    }
                }
                string node = Member(_runner, "CurrentNodeName") as string;
                if (node == null)
                {
                    object dlg = Member(_runner, "Dialogue");
                    if (dlg != null) node = (Member(dlg, "CurrentNode") as string) ?? (Member(dlg, "CurrentNodeName") as string);
                }
                object runningObj = Member(_runner, "IsDialogueRunning");
                if (runningObj is bool r && !r) node = null;
                node = node ?? "";
                if (node != _lastNode)
                {
                    if (node.Length > 0) Log("Dialogue node: " + node);
                    else Log("Dialogue node ended: " + _lastNode);
                    _lastNode = node;
                }
            }
            catch (Exception e) { if (!_runnerErr) { _runnerErr = true; Log("Dialogue node: error " + e.Message); } }
        }

        private object _runner;
        private Type _runnerType;
        private bool _runnerDiag, _runnerErr;

        private void OnDialogLine(object data)
        {
            try { Log("Dialogue line: " + (data != null ? Member(data, "lineKey") : "?") + (_lastNode.Length > 0 ? " | node " + _lastNode : "")); } catch { }
        }

        private void OnSplash(Collider col, Vector3 point)
        {
            try
            {
                if (_body == null || col == null) return;
                if (!col.transform.IsChildOf(_body.transform.root)) return;
                string bone = NearestBone(point, out byte zone);
                string key = ZoneNames[zone];
                float last;
                if (_splashSeen.TryGetValue(key, out last) && Time.unscaledTime - last < 2f) return;
                _splashSeen[key] = Time.unscaledTime;
                Log("Water hit: " + PathOf(col.transform) + (bone != null ? " | os " + bone + " -> " + key + Side(point, zone) : ""));
            }
            catch { }
        }

        // Level list of the game (read only). Shows the route versions of levels 11 to 15.
        private readonly HashSet<int> _flowsDumped = new HashSet<int>();
        private void DumpLevelFlow(object flow)
        {
            try
            {
                var asset = flow as UnityEngine.Object;
                if (asset == null || !_flowsDumped.Add(asset.GetInstanceID())) return;
                var sb = new StringBuilder("Level flow " + asset.name + ":");
                if (Member(flow, "levels") is Array levels)
                    for (int i = 0; i < levels.Length; i++)
                    {
                        var lc = levels.GetValue(i) as UnityEngine.Object;
                        if (lc == null) { sb.Append("\n  ").Append(i + 1).Append(" (vide)"); continue; }
                        var dd = Member(lc, "dragonDescriptor") as UnityEngine.Object;
                        sb.Append("\n  ").Append(i + 1).Append(" ").Append(lc.name)
                          .Append(" | dragon ").Append(dd != null ? dd.name : "?")
                          .Append(" | ").Append(Member(lc, "levelEvaluationType"))
                          .Append(" | ").Append(Member(lc, "weatherState"))
                          .Append(" | set [").Append(Join(Member(lc, "setFlags"))).Append("]")
                          .Append(" | end [").Append(Join(Member(lc, "endFlags"))).Append("]")
                          .Append(" | spawn ").Append(Member(lc, "dragonSpawnFlag"))
                          .Append(" | intro ").Append(Member(lc, "dialogIntro"))
                          .Append(" | outro ").Append(Member(lc, "dialogOutro"));
                    }
                Log(sb.ToString());
                if (_flowType != null)
                {
                    var all = Resources.FindObjectsOfTypeAll(_flowType);
                    Log("Level flows loaded: " + string.Join(", ", all.Select(o => o.name + " (" + ((Member(o, "levels") as Array)?.Length ?? 0) + ")").ToArray()));
                    foreach (var o in all) if (o != asset) DumpLevelFlow(o);
                }
            }
            catch (Exception e) { Log("Level flow: not readable (" + e.Message + ")"); }
        }

        private static string Join(object list)
        {
            if (!(list is System.Collections.IEnumerable e) || list is string) return "";
            var parts = new List<string>();
            foreach (var x in e) if (x != null) parts.Add(x.ToString());
            return string.Join(", ", parts.ToArray());
        }

        // Story flags (read only). Logged in full at level start, then each change.
        private Dictionary<string, string> _flags;
        private float _nextFlagRead;
        private static MethodInfo _flagsGetAll;
        private Dictionary<string, string> ReadFlags()
        {
            if (_flagsGetAll == null)
            {
                Type ft = Type.GetType("WalkNWash.Flags.Flags, Assembly-CSharp");
                _flagsGetAll = ft != null ? ft.GetMethod("GetAll", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, null, Type.EmptyTypes, null) : null;
                if (_flagsGetAll == null) return null;
            }
            object all = Call(_flagsGetAll, null);
            if (!(all is System.Collections.IEnumerable list)) return null;
            var d = new Dictionary<string, string>();
            foreach (var e in list)
            {
                if (e == null) continue;
                string id = Member(e, "id") as string;
                if (id == null) continue;
                string type = Convert.ToString(Member(e, "type"));
                d[id] = type == "STRING" ? "\"" + Member(e, "stringValue") + "\"" : Convert.ToString(Member(e, "boolValue"));
            }
            return d;
        }

        private void LogAllFlags()
        {
            try
            {
                var d = ReadFlags();
                if (d == null) { Log("Flags: not readable"); return; }
                _flags = d;
                Log("Flags (" + d.Count + "): " + string.Join(", ", d.OrderBy(k => k.Key).Select(k => k.Key + "=" + k.Value).ToArray()));
            }
            catch (Exception e) { Log("Flags: not readable (" + e.Message + ")"); }
        }

        private void WatchFlags()
        {
            if (Time.unscaledTime < _nextFlagRead) return;
            _nextFlagRead = Time.unscaledTime + 1f;
            try
            {
                var d = ReadFlags();
                if (d == null) return;
                if (_flags != null)
                {
                    foreach (var k in d) { string old; if (!_flags.TryGetValue(k.Key, out old) || old != k.Value) Log("Flag: " + k.Key + " = " + k.Value + (old != null ? " (avant " + old + ")" : "")); }
                    foreach (var k in _flags) if (!d.ContainsKey(k.Key)) Log("Flag removed: " + k.Key);
                }
                _flags = d;
            }
            catch { }
        }

        private void ReadGameSignals()
        {
            object state = State;
            if (state == null) return;
            HookSplash();
            WatchFlags();
            WatchDialogue();

            // Real PROPRE bar: WalkNWashSceneState.cleanEvaluate.currentEvaluation.cleanPercentage
            object evaluate = Member(state, "cleanEvaluate");
            object eval = evaluate != null ? Member(evaluate, "currentEvaluation") : null;
            if (eval != null)
            {
                float clean = Member(eval, "cleanPercentage") is float c ? c : -1f;
                float soap = Member(eval, "soapPercentage") is float so ? so : -1f;
                int step = Mathf.FloorToInt(clean * 20f);
                if (clean >= 0 && step != _lastBarStep)
                {
                    _lastBarStep = step;
                    Log("PROPRE bar: " + (clean * 100f).ToString("0.0", CultureInfo.InvariantCulture) + " %, SAVONNEUX " + (soap * 100f).ToString("0.0", CultureInfo.InvariantCulture) + " %");
                }
            }

            // Dragon barks: reactions, poses, heart...
            var args = new object[1];
            if (_activeDragon != null && Call(_activeDragon, null, args) is bool ok && ok && args[0] != null)
            {
                object barker = Member(args[0], "barker");
                if (barker != null && !(barker is UnityEngine.Object u && u == null))
                {
                    var parts = new List<string>();
                    AddBark(parts, "base", Member(barker, "baseMachine"));
                    if (Member(barker, "flinchMachines") is System.Collections.IEnumerable list)
                    { int i = 0; foreach (object m in list) AddBark(parts, "flinch" + i++, m); }
                    string text = string.Join(" | ", parts.ToArray());
                    if (text != _barkText) { _barkText = text; Log("Bark: " + text); }
                }
            }

            // Hand touches (PlapperHand.lastPlapTime changes at each touch)
            if (_hand == null) _hand = FindByTypeName("PlapperHand");
            if (_hand != null)
            {
                double t = Member(_hand, "lastPlapTime") is double d ? d : -1;
                if (t != _lastPlap && _lastPlap >= 0)
                {
                    var col = Member(_hand, "plapCollider") as Collider;
                    Vector3 pos = Member(_hand, "plapPosition") is Vector3 v ? v : Vector3.zero;
                    string bone = NearestBone(pos, out byte zone);
                    Log("Hand touch: " + (col != null ? PathOf(col.transform) : "?") + (bone != null ? " | os " + bone + " -> " + ZoneNames[zone] + Side(pos, zone) : ""));
                }
                _lastPlap = t;
            }

            // Dialogue line keys (for dialogue checks)
            Type lib = Type.GetType("DialogLineLibrary, Assembly-CSharp");
            object libInstance = lib != null ? lib.GetField("_instance", Any)?.GetValue(null) : null;
            if (libInstance == null || (libInstance is UnityEngine.Object li && li == null))
            {
                if (_libCache == null && lib != null && Time.unscaledTime >= _nextFind) { _nextFind = Time.unscaledTime + 2f; _libCache = UnityEngine.Object.FindFirstObjectByType(lib); _agentCache = null; }
                libInstance = _libCache;
            }
            if (libInstance != null && !(libInstance is UnityEngine.Object l0 && l0 == null))
            {
                MethodInfo get = lib.GetMethod("GetCurrentLineKey", Any, null, Type.EmptyTypes, null);
                string k = Call(get, libInstance) as string;
                if (k != null && k != _lineKey) { _lineKey = k; Log("Dialogue line: " + k); }
            }
            // Fallback: the animation agent also follows the line keys.
            
            {
                Type agent = Type.GetType("Raliv.AnimationSystem.RalivAnimator, Assembly-CSharp");
                if (_agentCache == null && agent != null && Time.unscaledTime >= _nextFind2) { _nextFind2 = Time.unscaledTime + 2f; _agentCache = UnityEngine.Object.FindFirstObjectByType(agent); }
                var any = _agentCache;
                string k2 = any != null ? Member(any, "currentLineKey") as string : null;
                if (!string.IsNullOrEmpty(k2) && k2 != _lineKey2) { _lineKey2 = k2; Log("Dialogue line (animator): " + k2); }
            }
            if (libInstance != null && !(libInstance is UnityEngine.Object lu && lu == null))
            {
                string key = Member(libInstance, "_currentLineKey") as string;
                if (key != _lineKey) { _lineKey = key; if (!string.IsNullOrEmpty(key)) Log("Dialogue line: " + key); }
            }
        }

        private static MethodInfo _describe;
        private static void AddBark(List<string> parts, string label, object machine)
        {
            if (machine == null) return;
            object bark = Member(machine, "currentBark");
            if (bark == null) return;
            if (_describe == null) _describe = bark.GetType().GetMethod("GetDescription", Any, null, Type.EmptyTypes, null);
            MethodInfo m = bark.GetType().GetMethod("GetDescription", Any, null, Type.EmptyTypes, null) ?? _describe;
            string desc = Call(m, bark) as string;
            string extra = Member(bark, "boolName") as string;
            parts.Add(label + ":" + bark.GetType().Name + (string.IsNullOrEmpty(desc) ? "" : " \"" + desc + "\"") + (string.IsNullOrEmpty(extra) ? "" : " [" + extra + "]"));
        }

        private static UnityEngine.Object FindByTypeName(string name)
        {
            Type t = Type.GetType(name + ", Assembly-CSharp");
            return t != null ? UnityEngine.Object.FindFirstObjectByType(t) : null;
        }

        // Level evaluator: type and its numbers (boots, sticks, bandages...)
        private void ReadEvaluator()
        {
            object state = State;
            object ev = state != null ? Member(state, "currentLevelEvaluator") : null;
            if (ev == null) return;
            var sb = new StringBuilder(ev.GetType().Name);
            for (Type t = ev.GetType(); t != null && t != typeof(object); t = t.BaseType)
                foreach (FieldInfo f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (!(f.FieldType.IsPrimitive || f.FieldType.IsEnum) || f.Name == "lastProgress") continue;
                    string v = Convert.ToString(f.GetValue(ev), CultureInfo.InvariantCulture);
                    if (f.FieldType == typeof(float)) v = ((float)f.GetValue(ev)).ToString("0.###", CultureInfo.InvariantCulture);
                    sb.Append(' ').Append(f.Name).Append('=').Append(v);
                }
            string text = sb.ToString();
            if (text != _evalText) { _evalText = text; Log("Evaluator: " + text); }
        }

        private void ReadParticles()
        {
            if (State == null) return;
            // Visual effects (VFX Graph), read by reflection: the heart is probably one of them.
            if (_vfxType == null) _vfxType = Type.GetType("UnityEngine.VFX.VisualEffect, UnityEngine.VFXModule");
            if (_vfxType != null)
            {
                PropertyInfo alive = _vfxType.GetProperty("aliveParticleCount");
                PropertyInfo asset = _vfxType.GetProperty("visualEffectAsset");
                foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsByType(_vfxType, FindObjectsSortMode.None))
                {
                    var c = o as Component;
                    if (c == null) continue;
                    int count = 0; try { count = (int)alive.GetValue(c, null); } catch { }
                    bool on = count > 0 && c.gameObject.activeInHierarchy;
                    bool was; _particles.TryGetValue(c.GetInstanceID(), out was);
                    _particles[c.GetInstanceID()] = on;
                    if (!on || was) continue;
                    var a2 = asset != null ? asset.GetValue(c, null) as UnityEngine.Object : null;
                    string vfxName = (a2 != null ? a2.name : "") + " " + c.name;
                    if ((_vfxIgnore.Value ?? "").Split(',').Any(w => w.Trim().Length > 0 && vfxName.IndexOf(w.Trim(), StringComparison.OrdinalIgnoreCase) >= 0)) continue;
                    string key = PathOf(c.transform) + " | " + (a2 != null ? a2.name : "?");
                    float last;
                    if (_particleSeen.TryGetValue(key, out last) && Time.unscaledTime - last < 5f) continue;
                    _particleSeen[key] = Time.unscaledTime;
                    Log("Visual effect: " + key);
                }
            }
            foreach (ParticleSystem ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
            {
                if (ps == null) continue;
                bool playing = ps.isPlaying && ps.particleCount > 0;
                bool was; _particles.TryGetValue(ps.GetInstanceID(), out was);
                _particles[ps.GetInstanceID()] = playing;
                if (!playing || was) continue;
                string path = PathOf(ps.transform);
                float last;
                if (_particleSeen.TryGetValue(path, out last) && Time.unscaledTime - last < 5f) continue;
                _particleSeen[path] = Time.unscaledTime;
                Log("Effect started: " + path);
            }
            foreach (Renderer r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r == null) continue;
                string n = r.name.ToLowerInvariant();
                if (!(n.Contains("heart") || n.Contains("love") || n.Contains("emote") || n.Contains("kiss") || n.Contains("pet"))) continue;
                bool visible = r.enabled && r.gameObject.activeInHierarchy;
                bool was; _particles.TryGetValue(r.GetInstanceID(), out was);
                _particles[r.GetInstanceID()] = visible;
                if (visible && !was) Log("Object visible: " + PathOf(r.transform));
            }
        }

        private static string Short(string s, int max) { return s.Length <= max ? s : s.Substring(0, max) + "..."; }

        // ---------------------------------------------------------------- snapshot and dump

        private void Snapshot()
        {
            var sb = new StringBuilder("SNAPSHOT\n").Append(_header).Append('\n').Append(_zonesText).Append('\n').Append(_aimText).Append('\n').Append(_animText).Append("\nAll watched values:");
            foreach (var kv in _watchValues.OrderBy(k => k.Key)) sb.Append("\n  ").Append(kv.Key).Append(" = ").Append(kv.Value);
            Log(sb.ToString());
        }

        private void DumpGameTypes()
        {
            _typesDumped = true;
            try
            {
                Assembly game = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "Assembly-CSharp");
                if (game == null) return;
                string path = System.IO.Path.Combine(Directory ?? ".", "game-types-" + SafeName(Application.version) + ".txt");
                if (File.Exists(path)) return;
                var sb = new StringBuilder("Drag'n Wash " + Application.version + " - classes of Assembly-CSharp (names only, no code)\n");
                Type[] types;
                try { types = game.GetTypes(); } catch (ReflectionTypeLoadException e) { types = e.Types.Where(t => t != null).ToArray(); }
                foreach (Type t in types.Where(t => !t.Name.StartsWith("<")).OrderBy(t => t.FullName))
                {
                    sb.Append('\n').Append(t.IsEnum ? "enum " : t.IsInterface ? "interface " : "class ").Append(t.FullName);
                    if (t.BaseType != null && t.BaseType != typeof(object)) sb.Append(" : ").Append(t.BaseType.Name);
                    if (t.IsEnum) { sb.Append(" { ").Append(string.Join(", ", Enum.GetNames(t))).Append(" }"); continue; }
                    const BindingFlags own = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
                    foreach (FieldInfo f in t.GetFields(own)) if (!f.Name.Contains("<")) sb.Append("\n    field ").Append(f.IsStatic ? "static " : "").Append(f.FieldType.Name).Append(' ').Append(f.Name);
                    foreach (MethodInfo m in t.GetMethods(own)) if (!m.Name.Contains("<") && !m.IsSpecialName) sb.Append("\n    method ").Append(m.IsStatic ? "static " : "").Append(m.Name).Append('(').Append(string.Join(", ", m.GetParameters().Select(p => p.ParameterType.Name).ToArray())).Append(')');
                }
                File.WriteAllText(path, sb.ToString());
                Log("Game types written to " + path);
            }
            catch (Exception e) { Logger.Warning("Probe: type list not written: " + e.Message); }
        }

        // ---------------------------------------------------------------- helpers

        private static string SafeName(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s ?? "") sb.Append(char.IsLetterOrDigit(c) || c == '.' || c == '_' || c == '-' ? c : '-');
            return sb.ToString();
        }

        private void Log(string line)
        {
            string stamped = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "  " + line;
            try { File.AppendAllText(_logPath, stamped + Environment.NewLine); } catch { }
            string first = stamped.Split('\n')[0];
            _recent.Add(Short(first, 140));
            if (_recent.Count > 8) _recent.RemoveAt(0);
        }

        private static object Call(MethodInfo method, object target, params object[] args)
        {
            if (method == null) return null;
            if (!method.IsStatic && target == null) return null;
            try { return method.Invoke(method.IsStatic ? null : target, args); } catch { return null; }
        }

        private static object Member(object target, string name)
        {
            Type t = target.GetType();
            FieldInfo f = t.GetField(name, Any);
            if (f != null) return f.GetValue(target);
            PropertyInfo p = t.GetProperty(name, Any);
            return p != null ? p.GetValue(target, null) : null;
        }

        // Unity Input System, read by reflection (the game does not use the old Input class).
        private static Type _keyboardType, _mouseType;

        private static bool KeyPressed(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            if (_keyboardType == null) _keyboardType = Type.GetType("UnityEngine.InputSystem.Keyboard, Unity.InputSystem");
            return Pressed(_keyboardType, key.Trim().ToLowerInvariant() + "Key");
        }

        private static bool MousePressed(string button)
        {
            if (_mouseType == null) _mouseType = Type.GetType("UnityEngine.InputSystem.Mouse, Unity.InputSystem");
            return Pressed(_mouseType, button);
        }

        private static bool Pressed(Type device, string control)
        {
            if (device == null) return false;
            object current = device.GetProperty("current", BindingFlags.Public | BindingFlags.Static)?.GetValue(null, null);
            if (current == null) return false;
            object c = device.GetProperty(control, BindingFlags.Public | BindingFlags.Instance)?.GetValue(current, null);
            if (c == null) return false;
            return c.GetType().GetProperty("wasPressedThisFrame")?.GetValue(c, null) is bool b && b;
        }
    }
}
