// DnW AP Probe 0.2.0: WRITE TESTS. These change the game. Each one is off until its key is pressed.
//  F2  hide the intimate parts (bone scale) ............ test 9
//  F3  skip the adult scenes (game's EndSexScene) ........ test 8
//  F4  lock one body zone for the sponge (cycle) ......... test 3
//  F5  stop at the end of a level, then back to menu ..... test 2
//  F6  block and hide ALL tools and objects, or give all back  test 4
//  F7  empty the bucket now .............................. test 5
// Harmony is found at run time (given by the DnW Mod Loader); no compile-time reference.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DnWModLoader.Config;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DnWAPProbe
{
    public sealed class IntimateHider : MonoBehaviour
    {
        public static ProbeMod Mod;
        private void LateUpdate() { if (Mod != null) Mod.HideIntimateNow(); }
    }

    public sealed partial class ProbeMod
    {
        private static ProbeMod _self;
        private byte _aimZone;

        private ConfigEntry<string> _hideKey, _skipKey, _zoneKey, _stopKey, _toolKey, _bucketKey;
        private ConfigEntry<bool> _hideOn, _skipOn, _stopOn, _emptyAtStart;
        private ConfigEntry<int> _zoneIndex;
        private ConfigEntry<string> _adultNodes;
        private static string[] s_adultWords = new string[0];
        private static bool s_skip;
        private ConfigEntry<bool> _blockAll;
        private static bool s_blockAll;
        private float _nextHide;
        private readonly Dictionary<Renderer, bool> _hiddenRenderers = new Dictionary<Renderer, bool>();
        // 0.2.12 censorship test: mount and sheath hidden, colliders off, interaction refused.
        internal static bool s_censor;
        private float _nextCensor;
        private readonly Dictionary<Renderer, bool> _censorRenderers = new Dictionary<Renderer, bool>();
        private readonly Dictionary<Collider, bool> _censorColliders = new Dictionary<Collider, bool>();

        private static bool s_stop, s_hide;
        private static int s_zone;
        private static float s_allowNextUntil;
        private float _menuAt = -1f, _endSceneAt = -1f;
        private bool _patched, _hiderMade;
        private int _bucketDoneLevel = -99;
        private readonly Dictionary<Transform, Vector3> _hiddenScales = new Dictionary<Transform, Vector3>();
        private static readonly Dictionary<string, float> s_rate = new Dictionary<string, float>();

        private static readonly int[] LockZones = { 0, 1, 3, 4, 5, 6, 7, 8, 10 };
        private static readonly string[] ToolLabels = { "aucun", "Eponge", "Seau", "Pistolet", "Robinet", "Jukebox", "Escabeau", "Caisse", "Portail (bouton)", "Trousse", "Poubelle", "Pied-de-biche" };
        private static readonly string[][] ToolWords =
        {
            new string[0],
            new[] { "sponge" }, new[] { "bucket" }, new[] { "power_washer", "sprayer", "washer" }, new[] { "watersource", "faucet" },
            new[] { "jukebox" }, new[] { "footstool", "ladder" }, new[] { "crate" }, new[] { "donebutton", "gate" },
            new[] { "medkit", "bandage", "firstaid" }, new[] { "trash", "garbage", "discard", "phoenix" }, new[] { "crowbar", "prybar" }
        };

        private void InitWriteTests()
        {
            _self = this;
            IntimateHider.Mod = this;
            _hideKey = Config.Bind("WriteTests", "HideIntimateKey", "f2", "Test 9: hide or show the intimate parts.");
            _skipKey = Config.Bind("WriteTests", "SkipScenesKey", "f3", "Test 8: skip the adult scenes on or off.");
            _zoneKey = Config.Bind("WriteTests", "LockZoneKey", "f4", "Test 3: choose the body zone the sponge may not clean (cycle).");
            _stopKey = Config.Bind("WriteTests", "StopAtEndKey", "f5", "Test 2: stop at the end of the level and go back to the menu, on or off.");
            _toolKey = Config.Bind("WriteTests", "BlockToolKey", "f6", "Test 4: block and hide all tools and objects, or give them all back.");
            _bucketKey = Config.Bind("WriteTests", "EmptyBucketKey", "f7", "Test 5: empty the bucket now.");
            _hideOn = Config.Bind("WriteTests", "HideIntimate", false, "State of test 9.");
            _skipOn = Config.Bind("WriteTests", "SkipScenes", false, "State of test 8.");
            _stopOn = Config.Bind("WriteTests", "StopAtEnd", false, "State of test 2.");
            _zoneIndex = Config.Bind("WriteTests", "LockZoneIndex", 0, "State of test 3 (0 = none).");
            _blockAll = Config.Bind("WriteTests", "BlockAllTools", false, "State of test 4.");
            _adultNodes = Config.Bind("WriteTests", "AdultDialogueWords", "JerkOff,jerkoff,_Cum,Mount,mount,SexScene,Conrad_idle_3", "Test 8: a dialogue whose node name contains one of these words is not started (or is stopped).");
            _emptyAtStart = Config.Bind("WriteTests", "EmptyBucketAtStart", false, "Test 5: empty the bucket each time the dragon is ready to wash.");
            Log("Write tests ready. Keys: " + _hideKey.Value + " hide, " + _skipKey.Value + " skip scenes, " + _zoneKey.Value + " lock zone, " + _stopKey.Value + " stop at end, " + _toolKey.Value + " block tool, " + _bucketKey.Value + " empty bucket");
        }

        private string WriteTestsLine()
        {
            return "Tests : [" + U(_hideKey) + "] cacher intime " + OnOff(_hideOn.Value)
                + " | [" + U(_skipKey) + "] sauter scenes " + OnOff(_skipOn.Value)
                + " | [" + U(_zoneKey) + "] zone bloquee " + (s_zone == 0 ? "aucune" : ZoneNames[s_zone])
                + "\n        [" + U(_stopKey) + "] stop fin de niveau " + OnOff(_stopOn.Value)
                + " | [" + U(_toolKey) + "] tout bloquer et cacher " + OnOff(_blockAll.Value)
                + " | [" + U(_bucketKey) + "] vider le seau" + (_emptyAtStart.Value ? " (auto)" : "")
                + " | censure " + OnOff(s_censor);
        }

        private static string U(ConfigEntry<string> k) { return (k.Value ?? "").ToUpperInvariant(); }
        private static string OnOff(bool b) { return b ? "OUI" : "non"; }

        private void UpdateWriteTests()
        {
            int zi = Mathf.Clamp(_zoneIndex.Value, 0, LockZones.Length - 1);
            s_zone = LockZones[zi];
            s_blockAll = _blockAll.Value;
            s_skip = _skipOn.Value;
            s_adultWords = (_adultNodes.Value ?? "").Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();
            if (s_skip && _lastNode.Length > 0 && IsAdultNode(_lastNode) && _lastNode != _stoppedNode) StopDialogue(_lastNode);
            s_stop = _stopOn.Value;
            s_hide = _hideOn.Value;

            if (KeyPressed(_hideKey.Value)) { _hideOn.Value = !_hideOn.Value; s_hide = _hideOn.Value; Log("Test 9: hide intimate = " + _hideOn.Value); if (!_hideOn.Value) RestoreIntimate(); }
            if (KeyPressed(_skipKey.Value)) { _skipOn.Value = !_skipOn.Value; Log("Test 8: skip adult scenes = " + _skipOn.Value); }
            if (KeyPressed(_zoneKey.Value)) { _zoneIndex.Value = (zi + 1) % LockZones.Length; Log("Test 3: sponge locked zone = " + (LockZones[_zoneIndex.Value] == 0 ? "none" : ZoneNames[LockZones[_zoneIndex.Value]])); }
            if (KeyPressed(_stopKey.Value)) { _stopOn.Value = !_stopOn.Value; Log("Test 2: stop at level end = " + _stopOn.Value); }
            if (KeyPressed(_toolKey.Value)) { _blockAll.Value = !_blockAll.Value; s_blockAll = _blockAll.Value; Log("Test 4: block and hide all = " + _blockAll.Value); if (s_blockAll) _nextHide = 0f; else ShowAllHidden(); }
            if (s_blockAll && Time.unscaledTime >= _nextHide) { _nextHide = Time.unscaledTime + 1f; HideBlocked(); }
            if (KeyPressed(_bucketKey.Value)) EmptyBucket("key");
            if (s_censor && Time.unscaledTime >= _nextCensor) { _nextCensor = Time.unscaledTime + 1f; HideCensored(); }

            if (!_patched && _stateType != null) { _patched = true; ApplyPatches(); }
            if (!_hiderMade) { _hiderMade = true; var go = new GameObject("DnWAPProbeHider"); UnityEngine.Object.DontDestroyOnLoad(go); go.AddComponent<IntimateHider>(); }

            if (_emptyAtStart.Value && _lastDragonState == "WaitingOnBeingWashed" && _bucketDoneLevel != _lastLevel)
            {
                _bucketDoneLevel = _lastLevel;
                EmptyBucket("level start");
            }
            if (_menuAt > 0 && Time.unscaledTime >= _menuAt) { _menuAt = -1f; GoToMenu(); }
            if (_endSceneAt > 0 && Time.unscaledTime >= _endSceneAt) { _endSceneAt = -1f; EndSexScene(); }
        }

        private void WriteTestsSceneLoaded(Scene scene)
        {
            _hiddenScales.Clear();
            _hiddenRenderers.Clear();
            _censorRenderers.Clear();
            _censorColliders.Clear();
            if (_skipOn.Value && scene.name.StartsWith("SexScene", StringComparison.Ordinal))
            {
                _endSceneAt = Time.unscaledTime + 1.5f;
                Log("Test 8: adult scene " + scene.name + " loaded, EndSexScene() in 1.5 s");
            }
        }

        // ---------------------------------------------------------------- Harmony, found at run time

        private void ApplyPatches()
        {
            Type harmonyType = FindType("HarmonyLib.Harmony");
            if (harmonyType == null)
            {
                // Not given by the loader: load the copy shipped with the probe.
                string own = System.IO.Path.Combine(Directory ?? ".", "0Harmony.dll");
                try { if (System.IO.File.Exists(own)) { Assembly.LoadFrom(own); Log("Write tests: loaded own 0Harmony.dll"); } } catch (Exception e) { Log("Write tests: own 0Harmony.dll failed (" + Inner(e) + ")"); }
                harmonyType = FindType("HarmonyLib.Harmony");
            }
            Type methodType = FindType("HarmonyLib.HarmonyMethod");
            if (harmonyType == null || methodType == null) { Log("Write tests: Harmony NOT found. Tests 2, 3, 4 off."); return; }
            Log("Write tests: Harmony found in " + harmonyType.Assembly.GetName().Name + " " + harmonyType.Assembly.GetName().Version);
            object harmony;
            MethodInfo patch;
            try
            {
                harmony = Activator.CreateInstance(harmonyType, "dnwap.probe.writetests");
                patch = harmonyType.GetMethods().FirstOrDefault(m => m.Name == "Patch" && m.GetParameters().Length >= 2 && m.GetParameters()[0].ParameterType == typeof(MethodBase));
                if (patch == null) { Log("Write tests: Harmony.Patch not found"); return; }
            }
            catch (Exception e) { Log("Write tests: Harmony start failed (" + Inner(e) + ")"); return; }

            Func<string, MethodInfo> mine = n => typeof(ProbeMod).GetMethod(n, BindingFlags.Static | BindingFlags.Public);
            Action<MethodBase, string> apply = (target, prefixName) =>
            {
                if (target == null) return;
                try
                {
                    object hm = Activator.CreateInstance(methodType, mine(prefixName));
                    var args = new object[patch.GetParameters().Length];
                    args[0] = target; args[1] = hm;
                    patch.Invoke(harmony, args);
                    Log("Patch ok: " + target.DeclaringType.Name + "." + target.Name + " <- " + prefixName);
                }
                catch (Exception e) { Log("Patch FAILED: " + target.DeclaringType.Name + "." + target.Name + " (" + Inner(e) + ")"); }
            };

            // Test 2 and trace of the level flow
            apply(_stateType.GetMethod("NextLevel", Any), "NextLevelPrefix");
            foreach (string n in new[] { "SkipLevel", "SetLevel", "StartCurrentLevel", "TryCheckForSexSceneNeeded", "_ForceSave", "TriggerExitAfterDelay" })
                foreach (var m in _stateType.GetMethods(Any).Where(x => x.Name == n && !x.IsGenericMethod)) apply(m, "TracePrefix");
            Type loader = FindType("SceneLoader");
            if (loader != null) apply(loader.GetMethod("LoadScene", Any), "TracePrefix");
            Type cut = FindType("YarnArbitraryCutsceneEnabler");
            if (cut != null) apply(cut.GetMethod("EndSexScene", Any), "TracePrefix");

            // Test 8: adult dialogue nodes
            Type runnerType = AppDomain.CurrentDomain.GetAssemblies().Select(a => { try { return a.GetType("Yarn.Unity.DialogueRunner", false); } catch { return null; } }).FirstOrDefault(t => t != null);
            if (runnerType != null)
                foreach (var m in runnerType.GetMethods(Any).Where(x => x.Name == "StartDialogue" && x.GetParameters().Length == 1 && x.GetParameters()[0].ParameterType == typeof(string)))
                    apply(m, "StartDialoguePrefix");
            else Log("Test 8: Yarn.Unity.DialogueRunner not found");

            // Test 4: every Interact(Tool) and CanInteract(Tool) of Interactable and its subclasses
            Type baseType = FindType("Interactable");
            if (baseType != null)
                foreach (Type t in baseType.Assembly.GetTypes().Where(x => baseType.IsAssignableFrom(x)))
                    foreach (var m in t.GetMethods(Any | BindingFlags.DeclaredOnly))
                    {
                        if (m.IsAbstract || m.GetParameters().Length != 1) continue;
                        if (m.Name == "Interact") apply(m, "InteractPrefix");
                        else if (m.Name == "CanInteract" && m.ReturnType == typeof(bool)) apply(m, "CanInteractPrefix");
                    }

            // Test 3: sponge rubbing
            Type sponge = FindType("com.gatordragongames.washnwalk.tools.ToolModelSponge");
            if (sponge != null)
            {
                try
                {
                    FieldInfo ev = sponge.GetField("spongeRubbed", Any);
                    var handler = Delegate.CreateDelegate(ev.FieldType, typeof(ProbeMod).GetMethod("OnSpongeRub", BindingFlags.Static | BindingFlags.Public));
                    ev.SetValue(null, Delegate.Combine((Delegate)ev.GetValue(null), handler));
                    Log("Sponge rub event: listening");
                }
                catch (Exception e) { Log("Sponge rub event: failed (" + Inner(e) + ")"); }
            }

            // Test 3 (0.2.2): soap and water particles that touch the dragon. Block them on the locked zone.
            foreach (string n in new[] { "WalkNWashParticleSystemSoap", "WalkNWashParticleSystemWater" })
            {
                Type t = FindType(n);
                if (t == null) { Log("Test 3: " + n + " not found"); continue; }
                MethodInfo m = t.GetMethod("OnFluidCollision", Any | BindingFlags.DeclaredOnly);
                if (m == null) { Log("Test 3: " + n + ".OnFluidCollision not found"); continue; }
                DescribeType(m.GetParameters()[0].ParameterType);
                DescribeType(t.BaseType);
                apply(m, "FluidPrefix");
            }
        }

        private static Type FindType(string fullName)
        {
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = null;
                try { t = a.GetType(fullName, false); } catch { }
                if (t != null) return t;
            }
            return null;
        }

        private static string Inner(Exception e) { while (e.InnerException != null) e = e.InnerException; return e.GetType().Name + ": " + e.Message; }

        private static bool Rate(string key, float seconds)
        {
            float now = Time.unscaledTime;
            if (s_rate.TryGetValue(key, out float next) && now < next) return false;
            s_rate[key] = now + seconds;
            return true;
        }

        // ---------------------------------------------------------------- prefixes (static, called by Harmony)

        public static void TracePrefix(MethodBase __originalMethod, object[] __args)
        {
            if (_self == null) return;
            string a = __args == null ? "" : string.Join(", ", __args.Select(x => Describe(x)).ToArray());
            _self.Log("Call: " + __originalMethod.DeclaringType.Name + "." + __originalMethod.Name + "(" + a + ") at level " + _self._lastLevel + ", state " + _self._lastDragonState);
        }

        public static bool NextLevelPrefix()
        {
            if (_self == null) return true;
            bool allowed = !s_stop || Time.unscaledTime < s_allowNextUntil;
            _self.Log("Call: WalkNWashSceneState.NextLevel() at level " + _self._lastLevel + (allowed ? " -> allowed" : " -> BLOCKED (test 2), menu in 2 s"));
            if (allowed) return true;
            _self._menuAt = Time.unscaledTime + 2f;
            return false;
        }

        public static bool InteractPrefix(object __instance, object[] __args)
        {
            if (_self == null) return true;
            if (s_menuOpen) return false; // clicks on the menu must not reach the game
            string d = DescribeInteractable(__instance, __args);
            bool cens = Censored(d);
            bool block = cens || Blocked(d);
            _self.Log("Interact: " + d + (cens ? " -> BLOCKED (censure)" : block ? " -> BLOCKED (test 4)" : " -> allowed"));
            return !block;
        }

        public static bool CanInteractPrefix(object __instance, object[] __args, ref bool __result)
        {
            if (_self == null) return true;
            if (s_menuOpen) { __result = false; return false; }
            if (!s_blockAll && !s_censor) return true;
            string d = DescribeInteractable(__instance, __args);
            if (!Blocked(d) && !Censored(d)) return true;
            __result = false;
            if (Rate("can:" + d, 5f)) _self.Log("CanInteract: " + d + " -> false (test 4)");
            return false;
        }

        private static readonly Dictionary<Type, MemberInfo> s_pointMember = new Dictionary<Type, MemberInfo>();

        // Finds a world position in the collision data (first Vector3 field or property), once per type.
        private static bool TryPoint(object data, out Vector3 p)
        {
            p = Vector3.zero;
            if (data == null) return false;
            Type t = data.GetType();
            if (!s_pointMember.TryGetValue(t, out MemberInfo mi))
            {
                var cands = t.GetFields(Any).Where(f => f.FieldType == typeof(Vector3)).Cast<MemberInfo>()
                    .Concat(t.GetProperties(Any).Where(q => q.PropertyType == typeof(Vector3) && q.GetIndexParameters().Length == 0).Cast<MemberInfo>()).ToList();
                mi = cands.FirstOrDefault(c => c.Name.IndexOf("pos", StringComparison.OrdinalIgnoreCase) >= 0 || c.Name.IndexOf("point", StringComparison.OrdinalIgnoreCase) >= 0)
                     ?? cands.FirstOrDefault(c => c.Name.IndexOf("normal", StringComparison.OrdinalIgnoreCase) < 0 && c.Name.IndexOf("vel", StringComparison.OrdinalIgnoreCase) < 0);
                s_pointMember[t] = mi;
                if (_self != null) _self.Log("Test 3: position read from " + t.Name + "." + (mi != null ? mi.Name : "NOTHING"));
            }
            if (mi == null) return false;
            try { p = (Vector3)(mi is FieldInfo ? ((FieldInfo)mi).GetValue(data) : ((PropertyInfo)mi).GetValue(data, null)); return true; } catch { return false; }
        }

        public static bool FluidPrefix(object __instance, object[] __args)
        {
            if (_self == null || __args == null || __args.Length == 0) return true;
            if (!TryPoint(__args[0], out Vector3 point)) return true;
            byte zone; string how;
            if (!_self.ZoneAtPoint(point, out zone, out how)) return true;
            string bone = how;
            string kind = __instance.GetType().Name.Replace("WalkNWashParticleSystem", "");
            bool block = s_zone != 0 && zone == s_zone;
            if (Rate("fluid:" + kind + block, 1f)) _self.Log("Fluid " + kind + " hit " + ZoneNames[zone] + " (" + bone + ")" + (block ? " -> BLOCKED (test 3)" : ""));
            return !block;
        }

        // Zone of a world point = zone of the nearest skin vertex (same rule as the dirt % per zone).
        private Mesh _baked;
        private SkinnedMeshRenderer _bakedFor;
        private byte[] _vertexZone;
        private Vector3[] _bakedVerts;
        private float _bakedAt = -1f;
        private readonly Dictionary<long, List<int>> _cells = new Dictionary<long, List<int>>();
        private const float Cell = 0.08f;

        private static long Key(int x, int y, int z) { return ((long)(x & 0x1FFFFF) << 42) | ((long)(y & 0x1FFFFF) << 21) | (long)(z & 0x1FFFFF); }

        private bool ZoneAtPoint(Vector3 point, out byte zone, out string how)
        {
            zone = 0; how = null;
            if (_body == null) return false;
            try
            {
                if (_bakedFor != _body || _vertexZone == null)
                {
                    _bakedFor = _body; _bakedAt = -1f;
                    Mesh m = _body.sharedMesh;
                    BoneWeight[] w = m.boneWeights;
                    Transform[] bones = _body.bones;
                    _vertexZone = new byte[m.vertexCount];
                    for (int i = 0; i < w.Length && i < _vertexZone.Length; i++)
                    {
                        int b = w[i].boneIndex0;
                        _vertexZone[i] = b >= 0 && b < bones.Length && bones[b] != null ? Zone(bones[b].name) : (byte)0;
                    }
                }
                if (Time.unscaledTime - _bakedAt > 0.03f)
                {
                    _bakedAt = Time.unscaledTime;
                    if (_baked == null) _baked = new Mesh();
                    _body.BakeMesh(_baked, true);
                    Transform t = _body.transform;
                    Matrix4x4 toWorld = Matrix4x4.TRS(t.position, t.rotation, Vector3.one);
                    _bakedVerts = _baked.vertices;
                    _cells.Clear();
                    for (int i = 0; i < _bakedVerts.Length; i++)
                    {
                        Vector3 v = toWorld.MultiplyPoint3x4(_bakedVerts[i]);
                        _bakedVerts[i] = v;
                        long k = Key(Mathf.FloorToInt(v.x / Cell), Mathf.FloorToInt(v.y / Cell), Mathf.FloorToInt(v.z / Cell));
                        if (!_cells.TryGetValue(k, out List<int> list)) _cells[k] = list = new List<int>();
                        list.Add(i);
                    }
                }
                int cx = Mathf.FloorToInt(point.x / Cell), cy = Mathf.FloorToInt(point.y / Cell), cz = Mathf.FloorToInt(point.z / Cell);
                int best = -1; float bestD = float.MaxValue;
                for (int dx = -2; dx <= 2; dx++) for (int dy = -2; dy <= 2; dy++) for (int dz = -2; dz <= 2; dz++)
                {
                    if (!_cells.TryGetValue(Key(cx + dx, cy + dy, cz + dz), out List<int> list)) continue;
                    foreach (int i in list)
                    {
                        float d = (_bakedVerts[i] - point).sqrMagnitude;
                        if (d < bestD) { bestD = d; best = i; }
                    }
                }
                if (best >= 0 && best < _vertexZone.Length)
                {
                    zone = _vertexZone[best];
                    how = "vertex " + best + ", " + Mathf.Sqrt(bestD).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " m";
                    return true;
                }
            }
            catch (Exception e) { if (Rate("zoneerr", 10f)) Log("Zone at point failed (" + Inner(e) + ")"); }
            // No skin vertex near: nearest bone, with no distance limit.
            Transform near = null; float nd = float.MaxValue;
            foreach (Transform b in _body.bones)
            {
                if (b == null) continue;
                float d = (b.position - point).sqrMagnitude;
                if (d < nd) { nd = d; near = b; }
            }
            if (near == null) return false;
            zone = Zone(near.name);
            how = "far, bone " + near.name;
            return true;
        }

        private void DescribeType(Type t)
        {
            if (t == null) return;
            var parts = new List<string>();
            foreach (var f in t.GetFields(Any)) parts.Add("field " + f.FieldType.Name + " " + f.Name);
            foreach (var q in t.GetProperties(Any)) parts.Add("prop " + q.PropertyType.Name + " " + q.Name);
            foreach (var m in t.GetMethods(Any | BindingFlags.DeclaredOnly)) parts.Add("method " + m.Name + "(" + string.Join(",", m.GetParameters().Select(x => x.ParameterType.Name).ToArray()) + ")");
            Log("Type " + t.FullName + " [" + t.Assembly.GetName().Name + "]: " + string.Join("; ", parts.ToArray()));
        }

        public static bool SpongePrefix()
        {
            if (_self == null || s_zone == 0 || _self._aimZone != s_zone) return true;
            if (Rate("sponge", 1f)) _self.Log("Sponge: blocked on zone " + ZoneNames[s_zone] + " (test 3)");
            return false;
        }

        public static void OnSpongeRub(Component sponge, Collider col, Vector3 point, Vector3 normal)
        {
            if (_self == null || !Rate("rub", 0.5f)) return;
            string bone = _self.NearestBone(point, out byte zone);
            _self.Log("Sponge rub: " + (col != null ? PathOf(col.transform) : "?") + (bone != null ? " | os " + bone + " -> " + ZoneNames[zone] : ""));
        }

        private static bool Blocked(string description)
        {
            if (!s_blockAll) return false;
            int h = description.IndexOf(" held=", StringComparison.Ordinal);
            string d = (h >= 0 ? description.Substring(0, h) : description).ToLowerInvariant();
            for (int i = 1; i < ToolWords.Length; i++) if (ToolWords[i].Any(w => d.Contains(w))) return true;
            return false;
        }

        private static string DescribeInteractable(object instance, object[] args)
        {
            var c = instance as Component;
            string s = instance.GetType().Name + " '" + (c != null ? PathOf(c.transform) : "?") + "'";
            try
            {
                FieldInfo f = instance.GetType().GetField("tool", Any);
                if (f != null) s += " tool=" + Describe(f.GetValue(instance));
            }
            catch { }
            if (args != null && args.Length > 0) s += " held=" + Describe(args[0]);
            return s;
        }

        private static string Describe(object o)
        {
            if (o == null) return "null";
            var u = o as UnityEngine.Object;
            if (u != null) return u ? u.name : "null";
            try
            {
                FieldInfo f = o.GetType().GetField("sceneNameOrKey", Any);
                if (f != null) return "scene " + f.GetValue(o);
            }
            catch { }
            return o.ToString();
        }

        // ---------------------------------------------------------------- actions

        private void GoToMenu()
        {
            Type loader = FindType("SceneLoader"), descType = FindType("SceneLoader+SceneLoadDescrption");
            try
            {
                if (loader != null && descType != null)
                {
                    object desc = Activator.CreateInstance(descType);
                    descType.GetField("sceneNameOrKey", Any).SetValue(desc, "StartScene");
                    descType.GetField("mode", Any).SetValue(desc, LoadSceneMode.Single);
                    loader.GetMethod("LoadScene", Any).Invoke(null, new[] { desc });
                    Log("Test 2: back to menu with SceneLoader.LoadScene(StartScene)");
                    return;
                }
            }
            catch (Exception e) { Log("Test 2: SceneLoader failed (" + Inner(e) + "), trying SceneManager"); }
            SceneManager.LoadScene("StartScene");
            Log("Test 2: back to menu with SceneManager.LoadScene(StartScene)");
        }

        private void EndSexScene()
        {
            try
            {
                Type t = FindType("YarnArbitraryCutsceneEnabler");
                MethodInfo m = t != null ? t.GetMethod("EndSexScene", Any) : null;
                if (m == null) { Log("Test 8: EndSexScene not found"); return; }
                m.Invoke(null, null);
                Log("Test 8: EndSexScene() called");
            }
            catch (Exception e) { Log("Test 8: EndSexScene failed (" + Inner(e) + ")"); }
        }

        private void EmptyBucket(string why)
        {
            int n = 0;
            try
            {
                Type bucket = FindType("com.gatordragongames.washnwalk.tools.ToolModelBucket"), level = FindType("BucketWaterLevel");
                if (bucket != null)
                    foreach (var o in Resources.FindObjectsOfTypeAll(bucket))
                    {
                        var c = o as Component;
                        if (c == null || !c.gameObject.scene.IsValid()) continue;
                        bucket.GetMethod("SetFillAmount", Any).Invoke(o, new object[] { 0f });
                        n++;
                    }
                if (level != null)
                    foreach (var o in Resources.FindObjectsOfTypeAll(level))
                    {
                        var c = o as Component;
                        if (c == null || !c.gameObject.scene.IsValid()) continue;
                        level.GetField("fillAmountTarget", Any).SetValue(o, 0f);
                        MethodInfo set = level.GetMethod("SetWaterLevel", Any);
                        if (set != null) set.Invoke(o, new object[] { 0f });
                    }
                Log("Test 5: bucket emptied (" + why + "), " + n + " bucket(s)");
            }
            catch (Exception e) { Log("Test 5: failed (" + Inner(e) + ")"); }
        }

        public void HideIntimateNow()
        {
            if (!s_hide || _body == null) return;
            foreach (Transform b in _body.bones)
            {
                if (b == null || Zone(b.name) != 10) continue;
                if (!_hiddenScales.ContainsKey(b)) { _hiddenScales[b] = b.localScale; if (_hiddenScales.Count == 1) Log("Test 9: hiding intimate bones of " + _body.name); }
                b.localScale = Vector3.one * 0.01f;
            }
        }

        private void RestoreIntimate()
        {
            foreach (var kv in _hiddenScales) if (kv.Key != null) kv.Key.localScale = kv.Value;
            Log("Test 9: " + _hiddenScales.Count + " bone(s) restored");
            _hiddenScales.Clear();
        }

        // Test 4: hide what is blocked. Renderers of the object, of the tool placed on it, else of its parent.
        private void HideBlocked()
        {
            Type baseType = FindType("Interactable");
            if (baseType == null) return;
            int before = _hiddenRenderers.Count;
            foreach (var o in Resources.FindObjectsOfTypeAll(baseType))
            {
                var c = o as Component;
                if (c == null || !c.gameObject.scene.IsValid() || !Blocked(DescribeInteractable(o, null))) continue;
                var list = new List<Renderer>(c.GetComponentsInChildren<Renderer>(true));
                try
                {
                    var placed = Member(o, "placedModel") as Component;
                    if (placed != null) list.AddRange(placed.GetComponentsInChildren<Renderer>(true));
                }
                catch { }
                try
                {
                    var anim = Member(o, "buttonAnimator") as Component; // red button of the gate
                    if (anim != null) list.AddRange(anim.GetComponentsInChildren<Renderer>(true));
                }
                catch { }
                Transform parent = c.transform.parent;
                if (parent != null && parent.name.IndexOf("DiscardBin", StringComparison.Ordinal) >= 0)
                    list.AddRange(parent.GetComponentsInChildren<Renderer>(true)); // the bin itself
                if (list.Count == 0 && parent != null && parent.parent != null && !parent.name.StartsWith("map_", StringComparison.Ordinal) && parent.name != "Interactables")
                    list.AddRange(parent.GetComponentsInChildren<Renderer>(true));
                foreach (var r in list)
                {
                    if (r == null) continue;
                    if (!_hiddenRenderers.ContainsKey(r)) _hiddenRenderers[r] = r.enabled;
                    r.enabled = false;
                }
            }
            // Drops of the faucet: hidden with the water source.
            foreach (var r in Resources.FindObjectsOfTypeAll<Renderer>())
            {
                if (r == null || !r.gameObject.scene.IsValid() || _hiddenRenderers.ContainsKey(r)) continue;
                if (PathOf(r.transform).IndexOf("water_drip", StringComparison.OrdinalIgnoreCase) < 0) continue;
                _hiddenRenderers[r] = r.enabled;
                r.enabled = false;
            }
            if (_hiddenRenderers.Count != before) Log("Test 4: " + _hiddenRenderers.Count + " renderer(s) hidden");
        }

        // Censorship: the mount (support) and the sheath (gaine). Not the delivery crates.
        private static readonly string[] CensorWords = { "mountframe", "onahole", "tool=mount", "tool=onahole" };

        private static bool Censored(string description)
        {
            if (!s_censor) return false;
            int h = description.IndexOf(" held=", StringComparison.Ordinal);
            string d = (h >= 0 ? description.Substring(0, h) : description).ToLowerInvariant();
            if (d.Contains("shipmentcrate")) return false;
            return CensorWords.Any(w => d.Contains(w));
        }

        private void HideCensored()
        {
            int before = _censorRenderers.Count + _censorColliders.Count;
            var roots = new List<Transform>();
            Type baseType = FindType("Interactable");
            if (baseType != null)
                foreach (var o in Resources.FindObjectsOfTypeAll(baseType))
                {
                    var c = o as Component;
                    if (c == null || !c.gameObject.scene.IsValid() || !Censored(DescribeInteractable(o, null))) continue;
                    roots.Add(c.transform);
                    try { var placed = Member(o, "placedModel") as Component; if (placed != null) roots.Add(placed.transform); } catch { }
                }
            // Objects with these names but no Interactable (models in the room).
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (t == null || !t.gameObject.scene.IsValid()) continue;
                string n = t.name.ToLowerInvariant();
                if ((n.Contains("mountframe") || n.Contains("onahole")) && !PathOf(t).ToLowerInvariant().Contains("shipmentcrate")) roots.Add(t);
            }
            foreach (var t in roots)
            {
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    if (!_censorRenderers.ContainsKey(r)) _censorRenderers[r] = r.enabled;
                    r.enabled = false;
                }
                foreach (var col in t.GetComponentsInChildren<Collider>(true))
                {
                    if (col == null) continue;
                    if (!_censorColliders.ContainsKey(col)) _censorColliders[col] = col.enabled;
                    col.enabled = false;
                }
            }
            int after = _censorRenderers.Count + _censorColliders.Count;
            if (after != before)
            {
                Log("Censure: " + _censorRenderers.Count + " renderer(s) and " + _censorColliders.Count + " collider(s) off");
                foreach (var t in roots.Distinct().Take(20)) Log("Censure: object " + PathOf(t));
            }
        }

        internal void ShowCensored()
        {
            foreach (var kv in _censorRenderers) if (kv.Key != null) kv.Key.enabled = kv.Value;
            foreach (var kv in _censorColliders) if (kv.Key != null) kv.Key.enabled = kv.Value;
            Log("Censure: off, " + _censorRenderers.Count + " renderer(s) and " + _censorColliders.Count + " collider(s) back");
            _censorRenderers.Clear();
            _censorColliders.Clear();
        }

        private void ShowAllHidden()
        {
            int n = 0;
            foreach (var kv in _hiddenRenderers) if (kv.Key != null) { kv.Key.enabled = kv.Value; n++; }
            _hiddenRenderers.Clear();
            Log("Test 4: " + n + " renderer(s) shown again");
        }

        private string _stoppedNode = "";

        private static bool IsAdultNode(string node) { return node != null && s_adultWords.Any(w => node.IndexOf(w, StringComparison.Ordinal) >= 0); }

        // Test 8: never start an adult dialogue node.
        public static bool StartDialoguePrefix(object[] __args)
        {
            if (_self == null || !s_skip || __args == null || __args.Length == 0) return true;
            string node = __args[0] as string;
            if (!IsAdultNode(node)) return true;
            _self.Log("Test 8: dialogue " + node + " NOT started");
            return false;
        }

        // Test 8: an adult node reached inside a running dialogue: stop the dialogue.
        private void StopDialogue(string node)
        {
            _stoppedNode = node;
            try
            {
                MethodInfo stop = _runner != null ? _runner.GetType().GetMethods(Any).FirstOrDefault(m => m.Name == "Stop" && m.GetParameters().Length == 0) : null;
                if (stop == null) { Log("Test 8: DialogueRunner.Stop() not found"); return; }
                stop.Invoke(_runner, null);
                Log("Test 8: dialogue " + node + " stopped");
            }
            catch (Exception e) { Log("Test 8: stop failed (" + Inner(e) + ")"); }
        }

        private static void AllowNextLevel() { s_allowNextUntil = Time.unscaledTime + 15f; }
    }
}
