// TEMPORARY tool, see Measure.cs: strength, surface, colour and position of each spot of dirt.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace DnWArchipelago.Game
{
    internal sealed partial class Body
    {
        private static string F(float v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }

        /// <summary>Call it after Measure().</summary>
        public List<string> DirtReport()
        {
            var report = new List<string>();
            Color32[] dirt = _read.GetPixels32();
            // The dirt image of the game itself, for the colour.
            Material material = Skin.sharedMaterial;
            Texture source = material != null && material.HasProperty(DirtyMap) ? material.GetTexture(DirtyMap) : null;
            Color32[] colour = null;
            if (source != null)
            {
                RenderTexture previous = RenderTexture.active;
                Graphics.Blit(source, _target);
                RenderTexture.active = _target;
                _read.ReadPixels(new Rect(0, 0, MaskSize, MaskSize), 0, 0, false);
                RenderTexture.active = previous;
                colour = _read.GetPixels32();
                report.Add("dirt image " + source.width + "x" + source.height);
            }

            // Triangle of each point, and the part of the skin that one point covers.
            Mesh mesh = Skin.sharedMesh;
            Vector3[] vertices = mesh.vertices;
            Vector2[] uv = mesh.uv;
            int[] tris = mesh.triangles;
            BoneWeight[] weights = mesh.boneWeights;
            Transform[] bones = Skin.bones;
            var triangle = new int[_map.Length];
            for (int i = 0; i < triangle.Length; i++) triangle[i] = -1;
            var surface = new float[_map.Length];
            float body = 0f;
            for (int t = 0; t + 2 < tris.Length; t += 3)
            {
                Vector3 a = vertices[tris[t]], b = vertices[tris[t + 1]], c = vertices[tris[t + 2]];
                Vector2 ua = uv[tris[t]] * MaskSize, ub = uv[tris[t + 1]] * MaskSize, uc = uv[tris[t + 2]] * MaskSize;
                float real = Vector3.Cross(b - a, c - a).magnitude / 2f;
                float flat = Mathf.Abs((ub.x - ua.x) * (uc.y - ua.y) - (uc.x - ua.x) * (ub.y - ua.y)) / 2f;
                body += real;
                if (flat < 1e-6f) continue;
                Vector2 low = Vector2.Min(ua, Vector2.Min(ub, uc)), high = Vector2.Max(ua, Vector2.Max(ub, uc));
                for (int y = Mathf.Max(0, Mathf.FloorToInt(low.y)); y <= Mathf.Min(MaskSize - 1, Mathf.FloorToInt(high.y)); y++)
                    for (int x = Mathf.Max(0, Mathf.FloorToInt(low.x)); x <= Mathf.Min(MaskSize - 1, Mathf.FloorToInt(high.x)); x++)
                    {
                        var p = new Vector2(x + 0.5f, y + 0.5f);
                        float s = (ub.x - ua.x) * (uc.y - ua.y) - (uc.x - ua.x) * (ub.y - ua.y);
                        float w0 = ((ub.x - p.x) * (uc.y - p.y) - (uc.x - p.x) * (ub.y - p.y)) / s, w1 = ((uc.x - p.x) * (ua.y - p.y) - (ua.x - p.x) * (uc.y - p.y)) / s;
                        int i = y * MaskSize + x;
                        bool inside = w0 >= 0f && w1 >= 0f && w0 + w1 <= 1f;
                        if (!inside && triangle[i] >= 0) continue;
                        if (!inside && (w0 < -0.5f || w1 < -0.5f || w0 + w1 > 1.5f)) continue;
                        triangle[i] = t; surface[i] = real / flat;
                    }
            }

            // Strength of the dirt in each zone. The mod counts a point above 10 of 255.
            var strength = new byte[_map.Length];
            for (int i = 0; i < strength.Length; i++) strength[i] = _map[i] == 0 ? (byte)0 : dirt[i].b;
            foreach (var zone in Enumerable.Range(0, _map.Length).Where(i => strength[i] > 10).GroupBy(i => _map[i] - 1).OrderBy(g => g.Key))
                report.Add("  " + (BodyZone)zone.Key + ": points >10 " + zone.Count() + ", >50 " + zone.Count(i => strength[i] > 50) + ", >100 " + zone.Count(i => strength[i] > 100) + ", >200 " + zone.Count(i => strength[i] > 200)
                    + ", max " + zone.Max(i => strength[i]) + ", surface " + F(1000f * zone.Sum(i => surface[i]) / body) + " of 1000");

            // Position in the rest pose, in percent of the size of the body: x, y, z.
            Bounds box = mesh.bounds;
            List<Spot> spots = Spot.Find(strength, MaskSize, 10);
            report.Add("  spots: " + spots.Count);
            foreach (Spot spot in spots.Take(40))
            {
                Vector3 centre = Vector3.zero;
                var names = new Dictionary<string, int>();
                int found = 0;
                foreach (int i in spot.Points)
                {
                    int t = triangle[i];
                    if (t < 0) continue;
                    found++;
                    centre += (vertices[tris[t]] + vertices[tris[t + 1]] + vertices[tris[t + 2]]) / 3f;
                    int bone = weights[tris[t]].boneIndex0;
                    string name = bone < bones.Length && bones[bone] != null ? bones[bone].name : "?";
                    int n; names.TryGetValue(name, out n); names[name] = n + 1;
                }
                if (found > 0) centre /= found;
                Vector3 at = centre - box.min;
                string text = "  spot " + spot.Points.Count + ": " + string.Join(" + ", spot.Points.GroupBy(i => _map[i] - 1).OrderByDescending(g => g.Count()).Select(g => (BodyZone)g.Key + " " + g.Count()).ToArray())
                    + ", strength max " + spot.Points.Max(i => strength[i]) + " average " + F((float)spot.Points.Average(i => (double)strength[i])) + ", surface " + F(1000f * spot.Points.Sum(i => surface[i]) / body)
                    + ", at " + Percent(at.x, box.size.x) + "/" + Percent(at.y, box.size.y) + "/" + Percent(at.z, box.size.z)
                    + ", bones " + string.Join(" ", names.OrderByDescending(n => n.Value).Take(3).Select(n => n.Key + ":" + n.Value).ToArray());
                if (colour != null) text += ", colour " + Average(spot.Points, i => colour[i].r) + "," + Average(spot.Points, i => colour[i].g) + "," + Average(spot.Points, i => colour[i].b) + "," + Average(spot.Points, i => colour[i].a);
                report.Add(text);
            }
            return report;
        }

        private static int Percent(float v, float size) { return size > 0f ? Mathf.RoundToInt(100f * v / size) : 0; }
        private static int Average(List<int> points, Func<int, byte> read) { return Mathf.RoundToInt((float)points.Average(i => (double)read(i))); }
    }
}
