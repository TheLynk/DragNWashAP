// Used only when the texture of the skin cannot be changed (see GreyBody.cs): a second skin with only the triangles of these zones, just above the real one.
// The idea of a second skin comes from Kobold Vision (KrazenLabs). This code is our own.
using System.Collections.Generic;
using System.Linq;
using DnWArchipelago.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace DnWArchipelago.Game
{
    internal sealed partial class Body
    {
        private const float ShadeLift = 0.003f;     // metres above the skin
        private static readonly Color ShadeColor = new Color(0.16f, 0.165f, 0.18f, 0.9f);
        private static Material _shadeMaterial;

        private GameObject _shadeObject;
        private SkinnedMeshRenderer _shade;
        private Mesh _shadeMesh, _shadeSource;
        private Zone _shadeZones;

        private string Overlay(Zone locked)
        {
            if (locked == Zone.None || Skin == null || !Skin.enabled || !Skin.gameObject.activeInHierarchy)
            {
                if (_shadeObject != null && _shadeObject.activeSelf) _shadeObject.SetActive(false);
                return null;
            }
            string text = null;
            if (_shadeObject == null || _shadeSource != Skin.sharedMesh || locked != _shadeZones)
            {
                if (_shadeObject == null || _shadeSource != Skin.sharedMesh) { EndShade(); if (!BeginShade()) return "ERROR: shader not found"; }
                _shadeZones = locked;
                int[] triangles = LockedTriangles(_shadeSource, locked);
                _shadeMesh.subMeshCount = 1;
                _shadeMesh.SetTriangles(triangles, 0, false);
                text = locked + ", " + triangles.Length / 3 + " triangles";
            }
            if (!_shadeObject.activeSelf) _shadeObject.SetActive(true);
            _shade.localBounds = Skin.localBounds;
            for (int i = 0; i < _shadeSource.blendShapeCount; i++) _shade.SetBlendShapeWeight(i, Skin.GetBlendShapeWeight(i));
            return text;
        }

        private int[] LockedTriangles(Mesh mesh, Zone locked)
        {
            BoneWeight[] weights = mesh.boneWeights;
            var list = new List<int>();
            for (int s = 0; s < mesh.subMeshCount; s++) if (mesh.GetTopology(s) == MeshTopology.Triangles) list.AddRange(LockedTriangles(mesh, weights, s, locked));
            return list.ToArray();
        }

        // The same zones as in the map of the dirt.
        private int[] LockedTriangles(Mesh mesh, BoneWeight[] weights, int part, Zone locked)
        {
            var list = new List<int>();
            int[] t = mesh.GetTriangles(part);
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                byte zone = OfBone(MainBone(weights[t[i]], weights[t[i + 1]], weights[t[i + 2]]));
                if ((ToZone((BodyZone)zone) & locked) == 0) continue;
                list.Add(t[i]); list.Add(t[i + 1]); list.Add(t[i + 2]);
            }
            return list.ToArray();
        }

        private bool BeginShade()
        {
            if (_shadeMaterial == null && !MakeShadeMaterial()) return false;
            _shadeSource = Skin.sharedMesh;
            _shadeMesh = Object.Instantiate(_shadeSource);
            _shadeMesh.name = "DnW Archipelago locked zones";
            Vector3[] vertices = _shadeSource.vertices, normals = _shadeSource.normals;
            if (normals.Length == vertices.Length)
            {
                float lift = ShadeLift / SkinScale();
                for (int i = 0; i < vertices.Length; i++) vertices[i] += normals[i].normalized * lift;
                _shadeMesh.vertices = vertices;
            }
            _shadeObject = new GameObject("DnW Archipelago locked zones") { layer = Skin.gameObject.layer };
            _shade = _shadeObject.AddComponent<SkinnedMeshRenderer>();
            _shade.sharedMesh = _shadeMesh;
            _shade.bones = Skin.bones;
            _shade.rootBone = Skin.rootBone;
            _shade.quality = Skin.quality;
            _shade.updateWhenOffscreen = Skin.updateWhenOffscreen;
            _shade.renderingLayerMask = Skin.renderingLayerMask;
            _shade.shadowCastingMode = ShadowCastingMode.Off;
            _shade.receiveShadows = false;
            _shade.lightProbeUsage = LightProbeUsage.Off;
            _shade.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _shade.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            _shade.sharedMaterial = _shadeMaterial;
            return true;
        }

        // The game uses the Universal Render Pipeline.
        private static bool MakeShadeMaterial()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null || !shader.isSupported) return false;
            var m = _shadeMaterial = new Material(shader) { name = "DnW Archipelago locked zones" };
            m.SetTexture("_BaseMap", Texture2D.whiteTexture);
            m.SetColor("_BaseColor", ShadeColor);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", (float)CullMode.Back);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            foreach (string pass in new[] { "DepthOnly", "DepthNormalsOnly", "MotionVectors", "ShadowCaster" }) m.SetShaderPassEnabled(pass, false);
            m.renderQueue = (int)RenderQueue.Transparent - 10;      // below the effects and Kobold Vision
            return true;
        }

        // Size in the world of one unit of the mesh, from a bone of the belly (the mod makes the intimate bones small).
        private float SkinScale()
        {
            Transform[] bones = Skin.bones;
            Matrix4x4[] poses = Skin.sharedMesh.bindposes;
            for (int i = 0; i < bones.Length && i < poses.Length; i++)
            {
                if (bones[i] == null || _boneZone[i] != (byte)BodyZone.Body) continue;
                float size = Mathf.Abs((bones[i].localToWorldMatrix * poses[i]).lossyScale.x);
                if (size > 1e-6f) return size;
            }
            return 1f;
        }

        private void EndShade()
        {
            if (_shadeObject != null) Object.Destroy(_shadeObject);
            if (_shadeMesh != null) Object.Destroy(_shadeMesh);
            _shadeObject = null; _shadeMesh = null; _shade = null; _shadeSource = null; _shadeZones = Zone.None;
        }
    }
}
