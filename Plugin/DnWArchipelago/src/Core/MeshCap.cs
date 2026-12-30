// Removes a part of a mesh and closes the skin over it. Used when adult_content is off. No Unity code, so the tests can run it.
using System;
using System.Collections.Generic;
using System.Linq;

namespace DnWArchipelago.Core
{
    public sealed class MeshCap
    {
        public readonly bool[] Removed;             // per vertex: moved to a flat cap
        public readonly double[] Points;            // new positions, x y z per vertex
        public readonly int[][] Ring;               // per removed vertex: the kept vertices around its cap, or null
        public readonly List<int>[] NewTriangles;   // per submesh: triangles that close an opening of the skin
        public int Caps, Islands, Openings;

        private readonly int[] _weld;               // vertices at the same place have the same number (texture seams split them)
        private readonly int[] _root;

        /// <param name="points">x y z per vertex.</param>
        /// <param name="triangles">Per submesh, three vertices per triangle.</param>
        /// <param name="part">Per vertex: 0 = other skin, 1 = only the part to remove.</param>
        public MeshCap(double[] points, int[][] triangles, double[] part, double limit)
        {
            int n = part.Length;
            Points = (double[])points.Clone();
            Removed = new bool[n];
            Ring = new int[n][];
            NewTriangles = triangles.Select(t => new List<int>()).ToArray();
            _weld = Weld(points, n);
            var gone = new bool[n];
            for (int i = 0; i < n; i++) if (part[i] > limit) gone[_weld[i]] = true;
            for (int i = 0; i < n; i++) Removed[i] = gone[_weld[i]];
            if (!Removed.Any(r => r)) return;

            // Groups of removed vertices, and the kept vertices around each group.
            _root = Enumerable.Range(0, n).ToArray();
            foreach (int[] t in triangles)
                for (int k = 0; k + 2 < t.Length; k += 3)
                    for (int e = 0; e < 3; e++) if (Removed[t[k + e]] && Removed[t[k + (e + 1) % 3]]) Join(_weld[t[k + e]], _weld[t[k + (e + 1) % 3]]);
            var rings = new Dictionary<int, HashSet<int>>();
            foreach (int[] t in triangles)
                for (int k = 0; k + 2 < t.Length; k += 3)
                    for (int e = 0; e < 3; e++)
                        for (int f = 0; f < 3; f++)
                        {
                            if (!Removed[t[k + e]] || Removed[t[k + f]]) continue;
                            HashSet<int> ring;
                            int group = Find(_weld[t[k + e]]);
                            if (!rings.TryGetValue(group, out ring)) rings[group] = ring = new HashSet<int>();
                            ring.Add(_weld[t[k + f]]);
                        }
            var groups = Enumerable.Range(0, n).Where(i => Removed[i]).GroupBy(i => Find(_weld[i])).ToList();
            var islands = new List<int[]>();
            int[] nearest = null;
            foreach (var g in groups)
            {
                HashSet<int> ring;
                if (!rings.TryGetValue(g.Key, out ring)) { islands.Add(g.ToArray()); continue; }
                Caps++;
                int[] around = ring.ToArray();
                if (nearest == null || around.Length > nearest.Length) nearest = around;
                Move(g, around);
            }
            Islands = islands.Count;

            // A separate piece can cover an opening of the skin. The opening is closed too.
            foreach (var loop in FindOpenings(points, triangles))
            {
                if (islands.Count == 0) break;
                int[] island = islands[0];
                islands.RemoveAt(0);
                int[] around = loop.SelectMany(x => new[] { x[0], x[1] }).Distinct().ToArray();
                Move(island, around);
                foreach (int[] x in loop) NewTriangles[x[2]].AddRange(new[] { x[1], x[0], island[0] });
                if (nearest == null) nearest = around;
                Openings++;
            }
            foreach (int[] island in islands) Move(island, nearest ?? new[] { island[0] });
        }

        private void Move(IEnumerable<int> vertices, int[] around)
        {
            var c = new double[3];
            foreach (int r in around) for (int a = 0; a < 3; a++) c[a] += Points[3 * r + a] / around.Length;
            foreach (int v in vertices) { Ring[v] = around; for (int a = 0; a < 3; a++) Points[3 * v + a] = c[a]; }
        }

        // Border edges of the kept skin that are inside the space of the removed part. Each edge: from, to, submesh.
        private IEnumerable<List<int[]>> FindOpenings(double[] p, int[][] triangles)
        {
            var c = new double[3];
            int count = Removed.Count(r => r);
            for (int i = 0; i < Removed.Length; i++) if (Removed[i]) for (int a = 0; a < 3; a++) c[a] += p[3 * i + a] / count;
            Func<int, double> far = i => Math.Sqrt(Enumerable.Range(0, 3).Sum(a => (p[3 * i + a] - c[a]) * (p[3 * i + a] - c[a])));
            double radius = Enumerable.Range(0, Removed.Length).Where(i => Removed[i]).Max(far);

            var edges = new Dictionary<long, int[]>();
            for (int s = 0; s < triangles.Length; s++)
                for (int k = 0; k + 2 < triangles[s].Length; k += 3)
                    for (int e = 0; e < 3; e++)
                    {
                        int from = triangles[s][k + e], to = triangles[s][k + (e + 1) % 3], a = _weld[from], b = _weld[to];
                        if (a == b) continue;
                        long key = ((long)Math.Min(a, b) << 32) | (uint)Math.Max(a, b);
                        int[] known;
                        if (edges.TryGetValue(key, out known)) known[3]++; else edges[key] = new[] { from, to, s, 1 };
                    }
            var border = edges.Values.Where(x => x[3] == 1 && !Removed[x[0]] && !Removed[x[1]]).ToList();
            foreach (int[] x in border) Join(_weld[x[0]], _weld[x[1]]);
            return border.GroupBy(x => Find(_weld[x[0]])).Select(g => g.ToList()).Where(g => g.Count >= 3 && g.All(x => far(x[0]) <= radius && far(x[1]) <= radius)).ToList();
        }

        private static int[] Weld(double[] p, int n)
        {
            double size = 0;
            for (int a = 0; a < 3; a++) { double min = double.MaxValue, max = double.MinValue; for (int i = 0; i < n; i++) { min = Math.Min(min, p[3 * i + a]); max = Math.Max(max, p[3 * i + a]); } size = Math.Max(size, max - min); }
            double grid = Math.Max(size, 1e-9) * 1e-6;
            var seen = new Dictionary<string, int>();
            var weld = new int[n];
            for (int i = 0; i < n; i++)
            {
                string key = Math.Round(p[3 * i] / grid) + "|" + Math.Round(p[3 * i + 1] / grid) + "|" + Math.Round(p[3 * i + 2] / grid);
                int first;
                if (!seen.TryGetValue(key, out first)) seen[key] = first = i;
                weld[i] = first;
            }
            return weld;
        }

        private int Find(int i) { while (_root[i] != i) i = _root[i] = _root[_root[i]]; return i; }
        private void Join(int a, int b) { _root[Find(a)] = Find(b); }
    }
}
