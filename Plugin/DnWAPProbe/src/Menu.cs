// DnW AP Probe 0.2.6: level menu. A key opens a window: choose a level, a route and the flags, then load.
// Works in the game scene only (PlayGame). It changes the save.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DnWModLoader.Config;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DnWAPProbe
{
    public sealed partial class ProbeMod
    {
        private ConfigEntry<string> _menuKey;
        private bool _menuOpen;
        private static bool s_menuOpen;
        private int _menuLevel = 8;
        private bool _menuAutoFlags = true;
        private Vector2 _menuScroll;
        private float _savedTimeScale = 1f;
        private CursorLockMode _savedLock = CursorLockMode.None;
        private bool _savedVisible = true;
        private readonly Dictionary<string, bool> _menuFlags = new Dictionary<string, bool>();

        private static readonly string[][] FlagGroups =
        {
            new[] { "Niveaux 1 a 7", "level_1", "level_1_complete", "has_talked_to_ryan", "level_5", "level_5_complete", "MedkitCompleted", "level_6_started", "DiscardedShoe" },
            new[] { "Niveau 8", "DeliveredMountFrame", "HasMountFrame", "BuiltMount", "conrad_used_mount_3", "conrad_jerked_off_3", "suggested_ryan_to_conrad" },
            new[] { "Niveau 10 (romance)", "PicnicCompleted", "ryan_romanced", "conrad_romanced", "ryan_conrad_romanced" },
            new[] { "Niveau 11", "DapUpCutscene", "DapUpCutsceneDone" },
            new[] { "Etat des objets", "PlacedMount", "PlacedMountForUse", "PicnicPlaced", "HasPhoenixFeather", "DragonDenyMount" },
            new[] { "Scenes et fins", "ryan_sex_scene", "finished_watching_ryan_sex_scene", "ryan_conrad_sex_scene", "conrad_sex_scene", "finished_watching_conrad_sex_scene", "alexander_romanced", "alexander_sex_scene" },
        };

        private static readonly string[] RomanceFlags = { "suggested_ryan_to_conrad", "ryan_romanced", "conrad_romanced", "ryan_conrad_romanced" };

        private void InitMenu()
        {
            _menuKey = Config.Bind("Probe", "MenuKey", "f1", "Opens the level menu (level, route, flags).");
            foreach (var g in FlagGroups) foreach (var f in g.Skip(1)) _menuFlags[f] = false;
            Route("conrad");
            ApplyAutoFlags();
        }

        private void UpdateMenu()
        {
            if (KeyPressed(_menuKey.Value)) SetMenu(!_menuOpen);
            if (_menuOpen) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        }

        private void SetMenu(bool open)
        {
            if (open == _menuOpen) return;
            _menuOpen = open;
            s_menuOpen = open;
            if (open) { _savedTimeScale = Time.timeScale; _savedLock = Cursor.lockState; _savedVisible = Cursor.visible; Time.timeScale = 0f; Log("Menu: open"); }
            else { Time.timeScale = _savedTimeScale <= 0f ? 1f : _savedTimeScale; Cursor.lockState = _savedLock; Cursor.visible = _savedVisible; Log("Menu: closed (cursor back to " + _savedLock + ", visible " + _savedVisible + ")"); }
        }

        private void Route(string r)
        {
            foreach (var f in RomanceFlags) _menuFlags[f] = false;
            if (r == "ryan") { _menuFlags["suggested_ryan_to_conrad"] = true; _menuFlags["ryan_romanced"] = true; }
            else if (r == "conrad") { _menuFlags["conrad_romanced"] = true; }
            else if (r == "both") { _menuFlags["suggested_ryan_to_conrad"] = true; _menuFlags["ryan_conrad_romanced"] = true; }
        }

        private string CurrentRoute()
        {
            if (_menuFlags["ryan_conrad_romanced"]) return "Ryan + Conrad";
            if (_menuFlags["ryan_romanced"]) return "Ryan";
            if (_menuFlags["conrad_romanced"]) return "Conrad";
            return "aucune";
        }

        // Flags a normal game has set before the chosen level, for the chosen route.
        private IEnumerable<string> FlagsBefore(int level)
        {
            if (level >= 2) { yield return "level_1"; yield return "level_1_complete"; yield return "has_talked_to_ryan"; }
            if (level >= 6) { yield return "level_5"; yield return "level_5_complete"; yield return "MedkitCompleted"; }
            if (level >= 7) { yield return "level_6_started"; yield return "DiscardedShoe"; }
            if (level >= 9) { yield return "DeliveredMountFrame"; yield return "HasMountFrame"; yield return "BuiltMount"; yield return "PlacedMount"; yield return "conrad_used_mount_3"; yield return "conrad_jerked_off_3"; }
            if (level >= 11) { yield return "PicnicCompleted"; yield return "PicnicPlaced"; }
            if (level >= 12) { yield return "DapUpCutscene"; yield return "DapUpCutsceneDone"; }
            if (level >= 12 && _menuFlags["ryan_conrad_romanced"]) yield return "ryan_conrad_sex_scene";
            if (level >= 14 && _menuFlags["ryan_romanced"]) { yield return "ryan_sex_scene"; yield return "finished_watching_ryan_sex_scene"; }
            if (level >= 15 && _menuFlags["conrad_romanced"]) { yield return "conrad_sex_scene"; yield return "finished_watching_conrad_sex_scene"; }
        }

        // 0.2.11: level 8 flags, for the censored mode (level 8 removed).
        private static readonly string[] Level8Flags = { "DeliveredMountFrame", "HasMountFrame", "BuiltMount", "PlacedMount", "PlacedMountForUse", "conrad_used_mount_3", "conrad_jerked_off_3" };

        // 0.2.11: the auto flags go into the check boxes. The load uses the boxes only,
        // so a box the player unchecks stays off (0.2.10 added them again at load).
        private void ApplyAutoFlags()
        {
            if (!_menuAutoFlags) return;
            foreach (var k in _menuFlags.Keys.ToList())
                if (!RomanceFlags.Contains(k)) _menuFlags[k] = false;
            foreach (var f in FlagsBefore(_menuLevel)) _menuFlags[f] = true;
        }

        private void DrawMenu()
        {
            if (!_menuOpen) return;
            var rect = new Rect(Screen.width / 2f - 380, Screen.height / 2f - 300, 760, 600);
            GUI.Box(rect, "");
            GUI.Box(rect, "");
            GUILayout.BeginArea(new Rect(rect.x + 10, rect.y + 8, rect.width - 20, rect.height - 16));
            GUILayout.Label("<b>DnW AP Probe : menu des niveaux</b>   (" + _menuKey.Value.ToUpperInvariant() + " pour fermer)");
            bool inGame = SceneManager.GetActiveScene().name == "PlayGame";
            if (!inGame) GUILayout.Label("<color=yellow>Lance d'abord une partie : le menu marche seulement dans un niveau.</color>");

            GUILayout.Label("Niveau : " + _menuLevel);
            GUILayout.BeginHorizontal();
            for (int i = 1; i <= 15; i++)
            {
                string label = (i == _menuLevel ? "[" + i + "]" : i.ToString());
                if (GUILayout.Button(label, GUILayout.Width(44))) { _menuLevel = i; ApplyAutoFlags(); }
            }
            GUILayout.EndHorizontal();

            GUILayout.Label("Route : " + CurrentRoute());
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Ryan")) { Route("ryan"); ApplyAutoFlags(); }
            if (GUILayout.Button("Conrad")) { Route("conrad"); ApplyAutoFlags(); }
            if (GUILayout.Button("Ryan + Conrad")) { Route("both"); ApplyAutoFlags(); }
            if (GUILayout.Button("Aucune romance")) { Route("none"); ApplyAutoFlags(); }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            bool auto = GUILayout.Toggle(_menuAutoFlags, " Cocher les drapeaux des niveaux d'avant (au choix du niveau)");
            if (auto != _menuAutoFlags) { _menuAutoFlags = auto; ApplyAutoFlags(); }
            if (GUILayout.Button("Sans niveau 8 (censure)", GUILayout.Width(200))) { foreach (var f in Level8Flags) _menuFlags[f] = false; }
            GUILayout.EndHorizontal();
            bool cens = GUILayout.Toggle(s_censor, " Censure : cacher le support et la gaine, sans collision (test)");
            if (cens != s_censor) { s_censor = cens; _nextCensor = 0f; Log("Censure: " + (cens ? "on" : "off")); if (!cens) ShowCensored(); }
            GUILayout.Label("Le chargement utilise seulement les cases cochées ci-dessous.");

            _menuScroll = GUILayout.BeginScrollView(_menuScroll, GUILayout.Height(300));
            foreach (var g in FlagGroups)
            {
                GUILayout.Label("<b>" + g[0] + "</b>");
                var names = g.Skip(1).ToArray();
                for (int i = 0; i < names.Length; i += 2)
                {
                    GUILayout.BeginHorizontal();
                    for (int j = i; j < i + 2 && j < names.Length; j++)
                        _menuFlags[names[j]] = GUILayout.Toggle(_menuFlags[names[j]], " " + names[j], GUILayout.Width(360));
                    GUILayout.EndHorizontal();
                }
            }
            GUILayout.EndScrollView();

            GUILayout.BeginHorizontal();
            GUI.enabled = inGame;
            if (GUILayout.Button("Charger le niveau " + _menuLevel, GUILayout.Height(36))) { SetMenu(false); LoadFromMenu(); }
            GUI.enabled = true;
            if (GUILayout.Button("Fermer", GUILayout.Height(36), GUILayout.Width(120))) SetMenu(false);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void LoadFromMenu()
        {
            var on = new HashSet<string>(_menuFlags.Where(kv => kv.Value).Select(kv => kv.Key));
            var off = _menuFlags.Keys.Where(k => !on.Contains(k)).ToList();
            JumpTo(_menuLevel, on, off);
        }

        private void JumpTo(int level, IEnumerable<string> flagsOn, IEnumerable<string> flagsOff)
        {
            try
            {
                if (_stateType == null) { Log("Menu: WalkNWashSceneState not found"); return; }
                const BindingFlags st = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                MethodInfo setFlag = _stateType.GetMethod("SetFlag", st, null, new[] { typeof(string), typeof(bool) }, null);
                if (setFlag == null) { Log("Menu: SetFlag not found"); return; }
                var onList = flagsOn.ToList();
                foreach (var f in onList) setFlag.Invoke(null, new object[] { f, true });
                foreach (var f in flagsOff) setFlag.Invoke(null, new object[] { f, false });
                Log("Menu: level " + level + ", route " + CurrentRoute() + ", flags on: " + string.Join(",", onList.ToArray()));

                MethodInfo setLevel = _stateType.GetMethod("SetLevel", st, null, new[] { typeof(int) }, null);
                MethodInfo skip = _stateType.GetMethod("SkipLevel", st, null, Type.EmptyTypes, null);
                if (setLevel == null) { Log("Menu: SetLevel not found"); return; }
                AllowNextLevel(); // test 2 must not block our own jump
                bool done = false;
                if (skip != null)
                {
                    // 0.2.10: level 1 uses the same path, from index -1
                    // (the game starts at -1 before PlayGame). 0.2.9 StartCurrentLevel gave no dragon.
                    try
                    {
                        setLevel.Invoke(null, new object[] { level - 2 });
                        skip.Invoke(null, null);
                        Log("Menu: SetLevel(" + (level - 2) + ") then SkipLevel()");
                        done = true;
                    }
                    catch (Exception e) { Log("Menu: SkipLevel path failed (" + Inner(e) + "), trying StartCurrentLevel"); }
                }
                if (!done)
                {
                    // Level 1: set index 0, then the game's own StartCurrentLevel().
                    // (0.2.6: reloading PlayGame failed, the game loaded the saved level again.)
                    setLevel.Invoke(null, new object[] { 0 });
                    MethodInfo start = _stateType.GetMethod("StartCurrentLevel", BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (start == null) { Log("Menu: StartCurrentLevel not found"); return; }
                    object target = null;
                    if (!start.IsStatic)
                    {
                        foreach (var o in Resources.FindObjectsOfTypeAll(_stateType))
                        {
                            var c = o as Component;
                            if (c != null && c.gameObject.scene.IsValid()) { target = o; break; }
                        }
                        if (target == null) { Log("Menu: no WalkNWashSceneState in the scene"); return; }
                    }
                    start.Invoke(target, null);
                    Log("Menu: SetLevel(0) then StartCurrentLevel()");
                }
            }
            catch (Exception e) { Log("Menu: load failed (" + Inner(e) + ")"); }
        }
    }
}
