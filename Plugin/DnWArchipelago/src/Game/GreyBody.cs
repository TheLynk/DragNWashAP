// The locked zones of the dragon are grey in the color texture of the skin. The light, the dirt and the soap of the game stay normal.
// KrazenLabs' mod Recolor (MIT) also replaces this texture: the names of the properties come from it. This code is our own and paints only some zones.
using System;
using System.Collections.Generic;
using System.Linq;
using DnWArchipelago.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace DnWArchipelago.Game
{
    internal sealed partial class Body
    {
        private static readonly int[] ColorMaps = { Shader.PropertyToID("_BaseColorMap"), Shader.PropertyToID("_BaseMap"), Shader.PropertyToID("_MainTex") };
        private static readonly string[] NotSkin = { "eye", "plaster" };
        private const int GreyMaxSize = 2048;
        private const float GreyMargin = 1.5f;      // pixels around each triangle: no line at the edges of the texture
        private const float GreyPart = 0.97f;       // 1 = flat grey, 0 = the normal color
        private static readonly Color GreyColor = new Color(0.19f, 0.195f, 0.21f);
        private static Material _greyPaint;
        private static bool? _greyTurned;           // the direction of the images of the graphics card

        private sealed class GreyMap { public Material Material; public int Property; public Texture Normal; public RenderTexture Grey; }
        private readonly List<GreyMap> _greyMaps = new List<GreyMap>();
        private readonly List<Material> _materials = new List<Material>();
        private Zone _greyZones;
        private bool _greyFailed;
        private int _greyAgain;

        /// <summary>Makes these zones grey. None = the normal color. Call it in each LateUpdate. Returns a text for the log when something changed.</summary>
        public string Shade(Zone locked)
        {
            if (_greyFailed) return Overlay(locked);
            bool again = locked == _greyZones;
            if (again && !GreyLost()) return null;
            _greyAgain = again ? _greyAgain + 1 : 0;
            EndGrey();
            if (_greyAgain > 20)
            {
                _greyFailed = true;
                return "the texture changes all the time, second skin: " + Overlay(locked);
            }
            _greyZones = locked;
            if (locked == Zone.None) return null;
            string text;
            try { text = BeginGrey(locked); }
            catch (Exception e) { text = null; _greyProblem = e.GetType().Name + ": " + e.Message; }
            if (text != null) return locked + ", texture: " + text;
            EndGrey();
            _greyFailed = true;
            return "texture not possible (" + _greyProblem + "), second skin: " + Overlay(locked);
        }

        private string _greyProblem = "";

        // The game or another mod can change the texture or the material. An image of the graphics card can also be lost.
        private bool GreyLost()
        {
            if (_greyMaps.Count == 0) return false;
            Skin.GetSharedMaterials(_materials);
            foreach (GreyMap g in _greyMaps)
                if (g.Material == null || !_materials.Contains(g.Material) || g.Material.GetTexture(g.Property) != g.Grey || !g.Grey.IsCreated()) return true;
            return false;
        }

        private string BeginGrey(Zone locked)
        {
            _greyProblem = "no color texture";
            Mesh mesh = Skin.sharedMesh;
            Vector2[] uv = mesh.uv;
            if (uv.Length != mesh.vertexCount) { _greyProblem = "no texture position"; return null; }
            if (_greyPaint == null)
            {
                Shader shader = Shader.Find("Hidden/Internal-Colored");
                if (shader == null) { _greyProblem = "shader not found"; return null; }
                _greyPaint = new Material(shader) { name = "DnW Archipelago grey" };
                _greyPaint.SetInt("_SrcBlend", (int)BlendMode.One);
                _greyPaint.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                _greyPaint.SetInt("_Cull", 0);
                // Each pixel is painted only one time: the triangles are drawn some times, a little moved, at the same depth.
                _greyPaint.SetInt("_ZWrite", 1);
                _greyPaint.SetInt("_ZTest", (int)CompareFunction.Less);
            }
            if (_greyTurned == null) _greyTurned = FindTurned();

            // renderer.materials gives this dragon its own materials. So the materials of the game do not change.
            Material[] materials = Skin.materials;
            BoneWeight[] weights = mesh.boneWeights;
            var names = new List<string>();
            for (int i = 0; i < materials.Length; i++)
            {
                Material m = materials[i];
                if (m == null || NotSkin.Any(n => m.name.ToLowerInvariant().Contains(n))) continue;
                int property = ColorMaps.FirstOrDefault(p => m.HasProperty(p) && m.GetTexture(p) != null);
                if (property == 0) continue;
                int part = Mathf.Min(i, mesh.subMeshCount - 1);
                if (mesh.GetTopology(part) != MeshTopology.Triangles) continue;
                int[] triangles = LockedTriangles(mesh, weights, part, locked);
                if (triangles.Length == 0) continue;
                Texture normal = m.GetTexture(property);
                var map = new GreyMap { Material = m, Property = property, Normal = normal, Grey = PaintGrey(normal, uv, triangles) };
                _greyMaps.Add(map);
                m.SetTexture(property, map.Grey);
                names.Add(m.name + " " + normal.name + " " + map.Grey.width + "x" + map.Grey.height + ", " + triangles.Length / 3 + " triangles");
            }
            return names.Count == 0 ? null : string.Join("; ", names.ToArray()) + (_greyTurned.Value ? ", turned" : "");
        }

        private static RenderTexture PaintGrey(Texture normal, Vector2[] uv, int[] triangles)
        {
            int divide = 1;
            while (Mathf.Max(normal.width, normal.height) / divide > GreyMaxSize) divide *= 2;
            int width = Mathf.Max(1, normal.width / divide), height = Mathf.Max(1, normal.height / divide);
            var grey = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, normal.isDataSRGB ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear)
            {
                name = normal.name + " (locked zones)", useMipMap = true, autoGenerateMips = false,
                wrapMode = normal.wrapMode, filterMode = normal.filterMode, anisoLevel = normal.anisoLevel,
            };
            grey.Create();
            var points = new Vector3[uv.Length];
            for (int i = 0; i < uv.Length; i++) points[i] = new Vector3(uv[i].x, _greyTurned.Value ? 1f - uv[i].y : uv[i].y, 0f);
            var shape = new Mesh { name = "DnW Archipelago", indexFormat = IndexFormat.UInt32, vertices = points };
            shape.colors32 = Enumerable.Repeat(new Color32(255, 255, 255, 255), points.Length).ToArray();
            shape.SetTriangles(triangles, 0);

            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(normal, grey);
            RenderTexture.active = grey;
            GL.Clear(true, false, Color.clear);
            Color c = GreyColor.linear * GreyPart;
            c.a = 1f;
            c = c.gamma;
            c.a = GreyPart;
            GL.PushMatrix(); GL.LoadOrtho();
            _greyPaint.SetColor("_Color", c);
            _greyPaint.SetPass(0);
            Graphics.DrawMeshNow(shape, Matrix4x4.identity);
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    if (x != 0 || y != 0) Graphics.DrawMeshNow(shape, Matrix4x4.Translate(new Vector3(x * GreyMargin / width, y * GreyMargin / height, 0f)));
            GL.PopMatrix();
            RenderTexture.active = previous;
            grey.GenerateMips();
            UnityEngine.Object.Destroy(shape);
            return grey;
        }

        // Paints the low half of a small image, then reads it.
        private static bool FindTurned()
        {
            var test = new RenderTexture(8, 8, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var read = new Texture2D(8, 8, TextureFormat.RGBA32, false, true);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = test;
            GL.Clear(true, true, Color.clear);
            GL.PushMatrix(); GL.LoadOrtho();
            _greyPaint.SetColor("_Color", Color.white);
            _greyPaint.SetPass(0);
            GL.Begin(GL.QUADS); GL.Color(Color.white);
            GL.Vertex3(0, 0, 0); GL.Vertex3(1, 0, 0); GL.Vertex3(1, 0.5f, 0); GL.Vertex3(0, 0.5f, 0);
            GL.End(); GL.PopMatrix();
            read.ReadPixels(new Rect(0, 0, 8, 8), 0, 0, false);
            RenderTexture.active = previous;
            Color32[] px = read.GetPixels32();
            UnityEngine.Object.Destroy(test); UnityEngine.Object.Destroy(read);
            bool low = px[8 + 4].r > 127, high = px[6 * 8 + 4].r > 127;
            if (low == high) throw new InvalidOperationException("the test image is wrong");
            return high;
        }

        private void EndGrey()
        {
            foreach (GreyMap g in _greyMaps)
            {
                // Another mod can have its own texture there now: keep it.
                if (g.Material != null && g.Material.GetTexture(g.Property) == g.Grey) g.Material.SetTexture(g.Property, g.Normal);
                if (g.Grey != null) { g.Grey.Release(); UnityEngine.Object.Destroy(g.Grey); }
            }
            _greyMaps.Clear();
            _greyZones = Zone.None;
        }
    }
}
