// Tools, zones, crates and adult objects: what the player may use now.
using System;
using System.Collections.Generic;
using System.Linq;
using DnWArchipelago.Core;
using UnityEngine;

namespace DnWArchipelago.Game
{
    internal sealed partial class Client
    {
        private enum Kind { Free, Sponge, Bucket, WaterGun, Faucet, Gate, Jukebox, Ladder, Crowbar, Medkit, Trash, Crate, Feather, Egg, Ham, Grapes, Melon, Stand, Sleeve, CrateContent, CrateSleeve, Litter }

        private const long Hidden = -1;     // refused, with no item to name
        private readonly Dictionary<int, Kind> _kinds = new Dictionary<int, Kind>();
        private readonly Dictionary<Renderer, bool> _hidden = new Dictionary<Renderer, bool>();
        private readonly HashSet<Component> _openedCrates = new HashSet<Component>();
        private readonly HashSet<Component> _shownCrates = new HashSet<Component>();
        private float _nextLocks;
        private readonly Dictionary<Transform, Vector3> _boneScales = new Dictionary<Transform, Vector3>();

        private static Kind KindOf(object interactable)
        {
            var c = interactable as Component;
            if (c == null) return Kind.Free;
            Client self = _self;
            Kind kind;
            if (self._kinds.TryGetValue(c.GetInstanceID(), out kind)) return kind;
            kind = Classify(c);
            self._kinds[c.GetInstanceID()] = kind;
            return kind;
        }

        private static Kind Classify(Component c)
        {
            string path = G.PathOf(c.transform);
            switch (c.GetType().Name)
            {
                case "InteractableBucketWetSponger": return Kind.Bucket;
                case "InteractableWaterSource": return Kind.Faucet;
                case "InteractableDismissButton": return Kind.Gate;
                case "InteractableJukebox": return Kind.Jukebox;
                case "InteractableCrate": return Kind.Crate;
            }
            if (path.IndexOf("DiscardBin", StringComparison.Ordinal) >= 0) return Kind.Trash;
            string tool = G.Name(G.Get(c, "tool"));
            switch (tool)
            {
                case "Sponge": return Kind.Sponge;
                case "Bucket": return Kind.Bucket;
                case "Sprayer": return Kind.WaterGun;
                case "Footstool": return Kind.Ladder;
                case "Crowbar": return Kind.Crowbar;
                case "Medkit": return Kind.Medkit;
                case "PhoenixFeather": return Kind.Feather;
                case "ForestDebris": case "Shoes": return Kind.Litter;    // on the dragon, the bin is above
                case "Egg": return Kind.Egg;
                case "Niku": return Kind.Ham;
                case "Grapes": return Kind.Grapes;
                case "Watermelon": return Kind.Melon;
            }
            bool sleeve = tool == "Onahole" || path.IndexOf("Onahole", StringComparison.Ordinal) >= 0;
            bool mount = tool == "Mount" || tool == "MountFrame" || path.IndexOf("MountFrame_", StringComparison.Ordinal) >= 0;
            if (!sleeve && !mount) return Kind.Free;
            if (path.IndexOf("crate/Contents", StringComparison.Ordinal) >= 0) return sleeve ? Kind.CrateSleeve : Kind.CrateContent;
            return sleeve ? Kind.Sleeve : Kind.Stand;
        }

        /// <summary>0 = free, Hidden = refused, else the item that is missing.</summary>
        private long MissingItem(Kind kind)
        {
            int dragon = _case.Dragon;
            long need;
            switch (kind)
            {
                case Kind.Sponge: need = Logic.SpongeItem(dragon); break;
                case Kind.Bucket: need = Item.Bucket; break;
                case Kind.WaterGun: need = Item.WaterGun; break;
                case Kind.Faucet: need = Item.Faucet; break;
                case Kind.Gate: need = Item.Gate; break;
                case Kind.Jukebox: need = Item.Jukebox; break;
                case Kind.Ladder: need = Item.Ladder; break;
                case Kind.Crowbar: need = Item.Crowbar; break;
                case Kind.Medkit: need = Item.Medkit; break;
                case Kind.Trash: need = Item.TrashCan; break;
                // In the hand and with no bin, a stick or a boot can never be put down.
                case Kind.Litter: need = Item.TrashCan; break;
                case Kind.Crate: if (_openingCrate) return 0; need = Item.Crowbar; break;
                case Kind.Feather: need = Item.PhoenixFeather; break;
                case Kind.Egg: case Kind.Ham: case Kind.Grapes: case Kind.Melon:
                    if (!Run.Options.PicnicItems) return 0;
                    need = Item.PicnicEgg + (kind - Kind.Egg); break;
                case Kind.CrateContent: case Kind.CrateSleeve:
                    if (!Run.Options.Adult || _case.Level != GameData.MountLevel) return Hidden;
                    if (kind == Kind.CrateSleeve && Logic.HasStand(dragon) && !Logic.HasFullMount(dragon)) return Logic.AdultItem(Item.Sleeve, dragon);
                    return Logic.HasStand(dragon) ? 0 : Logic.AdultItem(Item.Stand, dragon);
                case Kind.Stand: case Kind.Sleeve:
                    if (!Run.Options.Adult) return Hidden;
                    if (!Logic.HasStand(dragon)) return Logic.AdultItem(Item.Stand, dragon);
                    if (Logic.HasFullMount(dragon) || kind == Kind.Stand && _case.Level == GameData.MountLevel) return 0;
                    return Logic.AdultItem(Item.Sleeve, dragon);
                default: return 0;
            }
            return Logic.Has(need) ? 0 : need;
        }

        private bool InLevel { get { return Active && _case != null && (_phase == Phase.Playing || _phase == Phase.Launching); } }

        public static bool InteractPrefix(object __instance)
        {
            Client c = _self;
            if (c._windowOpen) return false;
            return !c.InLevel || c.MissingItem(KindOf(__instance)) == 0;
        }

        public static bool CanInteractPrefix(object __instance, ref bool __result)
        {
            Client c = _self;
            if (!c._windowOpen && (!c.InLevel || c.MissingItem(KindOf(__instance)) == 0)) return true;
            __result = false;
            return false;
        }

        // ------------------------------------------------------------ zones

        private bool _shadeFailed;

        /// <summary>Section 8.1: during the wash, the zones that the player does not have are grey on the dragon. Called in LateUpdate.</summary>
        private void ShadeLockedZones()
        {
            if (_body == null || _shadeFailed) return;
            Zone locked = Zone.None;
            if (InLevel && _showLocked.Value && _case.HasWash && Logic.FullBarCase != _case.Id && (_dragonState == "WalkingToWash" || _dragonState == "WaitingOnBeingWashed"))
                foreach (Zone z in GameData.BodyParts) if (!Logic.HasZone(z, _case.Dragon)) locked |= z;
            try { string text = _body.Shade(locked); if (text != null) { Log("Grey zones: " + text); _shadeFailed = text.Contains("ERROR"); } }
            catch (Exception e) { _shadeFailed = true; Log("ERROR grey zones: " + e); _body.Shade(Zone.None); }
        }

        private float _keepUntil;
        private Body _keepLogged;

        /// <summary>The sponge never washes a locked zone, not even over the edge of an open one.</summary>
        private void KeepLockedZones()
        {
            if (_body == null || !InLevel || Time.unscaledTime > _keepUntil) return;
            // At the end, the game (or HelpHiddenDirt) removes the last dirt of all zones. Do not bring it back.
            if (Logic.FullBarCase == _case.Id || _hiddenCase == _case.Id || G.Float(G.Get(G.Get(G.State, "cleanEvaluate"), "currentEvaluation"), "cleanPercentage", 0f) >= 0.999f) return;
            Zone locked = Zone.None;
            foreach (Zone z in GameData.BodyParts) if (!Logic.HasZone(z, _case.Dragon)) locked |= z;
            _body.KeepDirty(locked);
            if (_keepLogged != _body && _body.KeepInfo.Length > 0) { _keepLogged = _body; Log((_body.KeepFailed ? "ERROR: locked zones cannot stay dirty: " : "Locked zones stay dirty: ") + _body.KeepInfo); }
        }

        /// <summary>Before the game measures the clean bar. Without this, the bar counts the sponge on a locked zone for a moment:
        /// it jumped up to 34 points and opened the middle dialogue too early (log of December 30).</summary>
        public static void MeasurePrefix()
        {
            Client c = _self;
            if (c != null && c._phase == Phase.Playing && c.Run != null) c.Safe("locked zones", c.KeepLockedZones);
        }

        // ------------------------------------------------------------ clean bar

        private const float BarWait = 1f;       // seconds
        private readonly List<KeyValuePair<float, float>> _barRead = new List<KeyValuePair<float, float>>();    // time, value
        private float _barRaw, _barSteady;
        private object _barLast;

        /// <summary>The game can read the bar between the splash of the sponge and KeepLockedZones. Then the value is too high for
        /// a moment, and the bar goes up and down all the time. So, near a locked zone, the bar goes up only when the higher
        /// value stays for one second. It goes down at once.</summary>
        public static void BarPrefix(object[] __args)
        {
            Client c = _self;
            if (c == null || __args == null || __args.Length != 1) return;
            try
            {
                object read = __args[0];
                float value = c.SteadyBar(G.Float(read, "cleanPercentage"), G.Float(read, "soapPercentage"));
                c._barLast = read;
                if (value == c._barRaw) return;
                object steady = Activator.CreateInstance(read.GetType());
                G.Set(steady, "soapPercentage", G.Get(read, "soapPercentage"));
                G.Set(steady, "cleanPercentage", value);
                __args[0] = steady;
            }
            catch (Exception e) { if (c.Rate("error-bar", 60f)) c.Log("ERROR clean bar: " + e); }
        }

        private float SteadyBar(float raw, float soap)
        {
            float now = Time.unscaledTime;
            bool same = raw == _barRaw;
            _barRaw = raw;
            bool end = raw >= 0.999f && soap < 0.01f;       // the game removed the last dirt
            if (end || !InLevel || _body == null || now > _keepUntil + BarWait) { _barRead.Clear(); return _barSteady = raw; }
            if (_barRead.Count == 0 || now - _barRead[_barRead.Count - 1].Key > BarWait)
            {
                _barRead.Clear();
                if (!same) _barRead.Add(new KeyValuePair<float, float>(now, _barSteady));
            }
            _barRead.Add(new KeyValuePair<float, float>(now, raw));
            while (_barRead[0].Key < now - BarWait) _barRead.RemoveAt(0);
            return _barSteady = _barRead.Min(x => x.Value);
        }

        // If the game reads the bar only after a change, the last value must still arrive.
        private void FinishBar()
        {
            if (_barLast == null || _barRead.Count == 0 || _barRaw <= _barSteady || Time.unscaledTime - _barRead[_barRead.Count - 1].Key < BarWait + 0.1f) return;
            G.CallStatic(G.StateName, "CleanEvaluationUpdated", _barLast);
        }

        /// <summary>The value of the clean bar, from 0 to 1, or -1.</summary>
        private float ReadBar()
        {
            float raw = G.Float(G.Get(G.Get(G.State, "cleanEvaluate"), "currentEvaluation"), "cleanPercentage", -1f);
            return _barRead.Count > 0 && raw > _barSteady ? _barSteady : raw;
        }

        public static bool SoapPrefix(object[] __args)
        {
            Client c = _self;
            if (!c.InLevel || c._body == null || __args == null || __args.Length == 0) return true;
            if (Time.time < c._spongeHiddenUntil) return false;
            if (GameData.HiddenZones(c._case.Id, c.Run.Options.Adult) == Zone.None && GameData.BodyParts.All(z => c.Logic.HasZone(z, c._case.Dragon))) return true;
            c._keepUntil = Time.unscaledTime + 0.3f;
            object position = G.Get(__args[0], "position");
            if (!(position is Vector3)) return true;
            Zone zone = Body.ToZone(c._body.ZoneAt((Vector3)position));
            if (zone == Zone.None) return true;
            if (c.Logic.HasZone(zone, c._case.Dragon)) { c.Rub(zone); c.RubEdge(zone); return true; }
            // Some stains cross the edge of two zones (belly of Conrad 2). So the sponge also works a little over the edge, to reach
            // all of the open zone. KeepLockedZones keeps the locked side dirty.
            Zone near = c._body.ZonesNear((Vector3)position);
            Zone open = Zone.None;
            foreach (Zone z in GameData.BodyParts) if ((near & z) != 0 && c.Logic.HasZone(z, c._case.Dragon)) open |= z;
            if (open != Zone.None) { c.RubEdge(open); return true; }
            if (c.Rate("zone" + zone, 4f)) c.Toast(Lang.T("zone_locked", Lang.ItemName(c.Logic.ZoneItem(zone, c._case.Dragon))));
            return false;
        }

        // ------------------------------------------------------------ once a second

        private void UpdateLocks()
        {
            if (Time.unscaledTime < _nextLocks) return;
            _nextLocks = Time.unscaledTime + 1f;
            UpdateMount();
            UpdateCrates();
            UpdateHidden();
            if (Logic.Has(Item.PhoenixFeather) && !G.Flag("DiscardedShoe")) G.SetFlag("DiscardedShoe", true);
        }

        // The last item of the mount arrived during the level: the game puts the mount in the station.
        private void UpdateMount()
        {
            if (!MountReady(_case) || G.Flag("BuiltMount")) return;
            foreach (string f in MountFlags) G.SetFlag(f, true);
            Log("The mount is ready: it is in the station now.");
        }

        private int CratesToShow() { return Math.Max(0, Math.Min(2, Logic.Count(Item.Crate)) - Run.CratesOpened); }

        private void UpdateCrates()
        {
            var crates = G.InScene("InteractableCrate").OrderBy(c => c.name.Length).ThenBy(c => c.name).ToList();
            foreach (Component c in crates)
            {
                bool opened = G.Get(c, "opened") is bool o && o;
                if (!opened || !_shownCrates.Contains(c) || !_openedCrates.Add(c)) continue;
                int n = Run.CratesOpened;
                if (n < 2) Run.Check(Loc.Crates + n);
            }
            int wanted = CratesToShow();
            foreach (Component c in crates.Where(c => _shownCrates.Contains(c) && !_openedCrates.Contains(c))) wanted--;
            foreach (Component c in crates)
            {
                if (_shownCrates.Contains(c) || wanted <= 0 || G.Get(c, "opened") is bool o && o) continue;
                wanted--;
                _shownCrates.Add(c);
                Log("Crate shown: " + c.name);
            }
            if (_shownCrates.Count > 0 && !G.Flag("DeliveredMountFrame")) G.SetFlag("DeliveredMountFrame", true);
            foreach (Component c in crates)
            {
                bool mount = HoldsMount(c), opened = G.Get(c, "opened") is bool o && o;
                // The game hides the crates of level 8 itself when the mount is built.
                if (mount && opened && G.Flag("BuiltMount")) continue;
                bool show = mount || _shownCrates.Contains(c);
                if (show) for (Transform t = c.transform; t != null; t = t.parent) { if (!t.gameObject.activeSelf) t.gameObject.SetActive(true); }
                else if (c.gameObject.activeSelf) c.gameObject.SetActive(false);
                // The crates of the mount need no crowbar. A crate from an item gives a check, so the player opens it if possible.
                if (!mount || opened || Time.unscaledTime - _phaseAt <= 3f || _shownCrates.Contains(c) && Logic.Has(Item.Crowbar)) continue;
                _shownCrates.Remove(c);
                OpenCrate(c);
            }
        }

        // Level 8: the mount and its sleeve are in the two crates of the game. A crate is there when the player has the item inside.
        private bool HoldsMount(Component crate)
        {
            if (_case.Level != GameData.MountLevel || !Logic.HasStand(_case.Dragon)) return false;
            if (Logic.HasFullMount(_case.Dragon)) return true;
            var inside = crate.GetComponentsInChildren<Transform>(true).Where(t => t.parent != null && t.parent.name == "Contents" && t.gameObject.activeSelf).Select(t => t.name).ToList();
            bool onlySleeve = inside.Any(n => n.StartsWith("Onahole", StringComparison.Ordinal)) && !inside.Any(n => n.StartsWith("MountFrame", StringComparison.Ordinal));
            if (_cratesLogged.Add(crate.name)) Log("Level 8, " + crate.name + ": " + string.Join(", ", inside.ToArray()) + (onlySleeve ? ", hidden without the sleeve" : ""));
            return !onlySleeve;
        }

        private readonly HashSet<string> _cratesLogged = new HashSet<string>();
        private bool _openingCrate;

        private void OpenCrate(Component crate)
        {
            if (!Rate("open" + crate.GetInstanceID(), 5f)) return;
            Type toolType = G.Find("com.gatordragongames.washnwalk.tools.Tool");
            object crowbar = Resources.FindObjectsOfTypeAll(toolType).FirstOrDefault(t => t.name == "Crowbar");
            Log("Level 8: open " + crate.name + (crowbar == null ? " (no crowbar found)" : ""));
            _openingCrate = true;
            try { G.Method(crate.GetType(), "Interact", toolType).Invoke(crate, new[] { crowbar }); } catch (Exception e) { Log("Crate: " + G.Inner(e)); }
            finally { _openingCrate = false; }
        }

        // The models of the objects that the player does not have are hidden.
        private void UpdateHidden()
        {
            var now = new HashSet<Renderer>();
            foreach (Component c in G.InScene("Interactable"))
            {
                Kind kind = KindOf(c);
                if (kind == Kind.Free || kind == Kind.Crate || kind == Kind.Litter || MissingItem(kind) == 0) continue;
                AddRenderers(now, c);
                AddRenderers(now, G.Get(c, "placedModel") as Component);
                AddRenderers(now, G.Get(c, "buttonAnimator") as Component);
                Transform p = c.transform.parent;
                if (kind == Kind.Trash && p != null) AddRenderers(now, p);
            }
            if (!Logic.Has(Item.Faucet))
                foreach (Renderer r in Resources.FindObjectsOfTypeAll<Renderer>())
                    if (r != null && r.gameObject.scene.IsValid() && G.PathOf(r.transform).IndexOf("water_drip", StringComparison.OrdinalIgnoreCase) >= 0) now.Add(r);
            if (!Run.Options.Adult || _case.Level != GameData.MountLevel && !Logic.HasFullMount(_case.Dragon))
                foreach (Transform t in Resources.FindObjectsOfTypeAll<Transform>())
                    if (t != null && t.gameObject.scene.IsValid() && (t.name.StartsWith("MountFrame", StringComparison.Ordinal) || t.name.StartsWith("Onahole", StringComparison.Ordinal))) AddRenderers(now, t);

            foreach (Renderer r in _hidden.Keys.Where(r => r == null || !now.Contains(r)).ToList()) { if (r != null) r.enabled = _hidden[r]; _hidden.Remove(r); }
            foreach (Renderer r in now) { if (!_hidden.ContainsKey(r)) _hidden[r] = r.enabled; r.enabled = false; }
        }

        private static void AddRenderers(HashSet<Renderer> list, Component root)
        {
            if (root != null) foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true)) if (r != null) list.Add(r);
        }

        private void RestoreHidden()
        {
            foreach (var h in _hidden) if (h.Key != null) h.Key.enabled = h.Value;
            _hidden.Clear();
        }

        private void ClearLevelObjects()
        {
            _kinds.Clear(); _hidden.Clear(); _openedCrates.Clear(); _shownCrates.Clear(); _cratesLogged.Clear(); _boneScales.Clear();
            if (_body != null) { _body.Destroy(); _body = null; }
        }

        // ------------------------------------------------------------ adult content

        private static readonly string[] AdultNodes = { "JerkOff", "jerkoff", "jerk_off", "_Cum", "Mount", "mount", "SexScene", "Conrad_idle_3" };
        private static bool IsAdultNode(string node) { return node != null && AdultNodes.Any(w => node.IndexOf(w, StringComparison.Ordinal) >= 0); }

        public static bool StartDialoguePrefix(object[] __args)
        {
            Client c = _self;
            if (!c.InLevel || c.Run.Options.Adult || __args == null || __args.Length == 0 || !IsAdultNode(__args[0] as string)) return true;
            c.Log("Dialogue " + __args[0] + " not started (adult_content: false)");
            return false;
        }

        // Trust 0: nothing happens. Then each Trust raises the limit (see BonerUpdatePostfix).
        public static bool BonerAllowedPrefix(ref bool __result)
        {
            Client c = _self;
            if (!c.InLevel || (c.Run.Options.Adult && c.Logic.TrustLevel(c._case.Dragon) > 0)) return true;
            __result = false;
            return false;
        }

        public static void BonerUpdatePostfix(object __instance)
        {
            Client c = _self;
            if (!c.InLevel) return;
            int trust = c.Logic.TrustLevel(c._case.Dragon);
            if (trust >= 3) return;
            float limit = G.Float(__instance, "maxStimulation") * (trust == 0 ? 0f : trust == 1 ? 0.45f : 0.9f);
            if (G.Float(__instance, "stimulation") > limit) G.Set(__instance, "stimulation", limit);
        }

        public static bool CanMountPrefix(ref bool __result)
        {
            Client c = _self;
            if (!c.InLevel || (c.Logic.HasFullMount(c._case.Dragon) && c.Logic.TrustLevel(c._case.Dragon) >= 2)) return true;
            __result = false;
            return false;
        }

        // Lines that change when adult_content is off. The checks need these dialogues, so the dialogue still runs.
        // The texts are in lang/*.json: censor/<dialogue>/<number of the line>, or "other" for all other lines,
        // and choice1, choice2... or "only" when there is one choice. Another answer can change the number of a line.
        // Some dialogues have only one bad line. There, censor/<dialogue>/word1 is a pattern to find in the line or the choice, and text1 replaces it.
        private string _shownLine = "", _lineNode = "", _newLine;
        private int _lineNumber;
        private readonly Dictionary<Component, string> _newChoices = new Dictionary<Component, string>();
        private void CensorLines()
        {
            if (!InLevel || Run.Options.Adult) return;
            object running = G.Get(_runner, "IsDialogueRunning");
            string node = running is bool && (bool)running ? Convert.ToString(G.Get(G.Get(_runner, "Dialogue"), "CurrentNode")) : "";
            if (node != _lineNode) { _lineNode = node; _lineNumber = 0; _newLine = null; _newChoices.Clear(); if (node.Length == 0) _shownLine = ""; }
            if (node.Length == 0) return;
            string key = "censor/" + node + "/";
            object label = G.Get(G.Get(G.GetStatic("DialogCommands", "_instance"), "linePresenter"), "lineText");
            string text = Convert.ToString(G.Get(label, "text"));
            if (text.Length > 0 && text != _shownLine)
            {
                _lineNumber++;
                Log("Line " + _lineNumber + " of " + node + ": " + text);    // needed to find other lines to change
                _newLine = Lang.Find(key + _lineNumber) ?? Lang.Find(key + "other") ?? ByWord(key, text);
                if (_newLine != null) { text = _newLine; G.Set(label, "text", text); }
                _shownLine = text;
            }
            if (_newLine != null) G.Set(label, "maxVisibleCharacters", 99999);    // the length of the line changed
            bool words = Lang.Find(key + "word1") != null, change = words || Lang.Find(key + "only") != null;
            if (!change && !Rate("choices", 0.3f)) return;
            Component[] shown = G.InScene("Yarn.Unity.OptionItem").Where(c => c.gameObject.activeInHierarchy).OrderBy(c => c.transform.GetSiblingIndex()).ToArray();
            for (int i = 0; i < shown.Length; i++)
            {
                object choiceLabel = G.Get(shown[i], "text");
                string choice = Convert.ToString(G.Get(choiceLabel, "text")), mine;
                if (choice.Length == 0 || _newChoices.TryGetValue(shown[i], out mine) && mine == choice) continue;
                if (Rate("choice " + node + choice, 60f)) Log("Choice in " + node + ": " + choice);
                if (!change) continue;
                _newChoices[shown[i]] = mine = words ? ByWord(key, choice) ?? choice : shown.Length == 1 ? Lang.Find(key + "only") : Lang.Find(key + "choice" + (i + 1)) ?? Lang.Find(key + "only");
                G.Set(choiceLabel, "text", mine);
            }
        }

        private static string ByWord(string key, string text)
        {
            string word;
            for (int i = 1; (word = Lang.Find(key + "word" + i)) != null; i++)
                if (System.Text.RegularExpressions.Regex.IsMatch(text, word, System.Text.RegularExpressions.RegexOptions.IgnoreCase)) return Lang.Find(key + "text" + i);
            return null;
        }

        /// <summary>Called in LateUpdate, after the animations.</summary>
        public void HideIntimate()
        {
            if (!InLevel || Run.Options.Adult || _body == null || _body.Skin == null) return;
            if (_boneScales.Count == 0) foreach (Transform b in _body.Skin.bones) if (b != null && Body.ZoneOfBone(b.name) == BodyZone.Intimate) _boneScales[b] = b.localScale;
            foreach (Transform b in _boneScales.Keys) if (b != null) b.localScale = Vector3.one * 0.01f;
        }
    }

    internal sealed class LateHook : MonoBehaviour
    {
        public Action Late;
        private void LateUpdate() { if (Late != null) Late(); }
    }
}
