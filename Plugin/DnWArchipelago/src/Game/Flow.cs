// Start of a level, end of a level, return to the Archipelago menu, romance scenes.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using DnWArchipelago.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DnWArchipelago.Game
{
    internal sealed partial class Client
    {
        private enum Phase { None, Launching, Playing, Leaving, Scene, Measuring }

        private Phase _phase = Phase.None;
        private LevelCase _case;
        private Dictionary<string, bool> _startFlags = new Dictionary<string, bool>();
        private bool _ownLoad, _jumped, _menuChecked, _levelLoaded;
        private float _phaseAt, _menuAt = -1f, _onTargetAt = -1f;

        // Every flag that a level can read. All others stay as the game sets them.
        private static readonly string[] KnownFlags =
        {
            "level_1", "level_1_complete", "has_talked_to_ryan", "level_5", "level_5_complete", "MedkitCompleted", "level_6_started", "DiscardedShoe",
            "DeliveredMountFrame", "HasMountFrame", "BuiltMount", "PlacedMount", "PlacedMountForUse", "conrad_used_mount_3", "conrad_jerked_off_3",
            "suggested_ryan_to_conrad", "PicnicCompleted", "PicnicPlaced", "ryan_romanced", "conrad_romanced", "ryan_conrad_romanced", "alexander_romanced",
            "DapUpCutscene", "DapUpCutsceneDone", "ryan_sex_scene", "finished_watching_ryan_sex_scene", "conrad_sex_scene", "finished_watching_conrad_sex_scene",
            "ryan_conrad_sex_scene", "finished_watching_conrad_ryan_sex_scene", "alexander_sex_scene", "finished_watching_alexander_sex_scene",
            "HasPhoenixFeather", "DragonDenyMount", "DragonFinishedFromHandJob", "DragonOnaholeSexCompleted", "DragonOnaholeSexInProgress"
        };

        private static readonly string[] MountFlags = { "HasMountFrame", "BuiltMount", "PlacedMount" };

        // With mount_unlock: split, nothing of the mount is in the station before the player has both items. Level 8 has its own crates.
        private bool MountReady(LevelCase c) { return c.Mount && c.Level != GameData.MountLevel && Logic.HasFullMount(c.Dragon); }

        /// <summary>The story flags of a normal game just before this level, on the route of this case.</summary>
        private Dictionary<string, bool> FlagsFor(LevelCase c)
        {
            var f = KnownFlags.ToDictionary(x => x, x => false);
            Action<string[]> on = names => { foreach (string n in names) f[n] = true; };
            int level = c.Level;
            if (level >= 2) on(new[] { "level_1", "level_1_complete", "has_talked_to_ryan" });
            if (level >= 6) on(new[] { "level_5", "level_5_complete", "MedkitCompleted" });
            if (level >= 7) on(new[] { "level_6_started" });
            if (level >= 11) on(new[] { "PicnicCompleted", "PicnicPlaced" });
            if (level >= 12) on(new[] { "DapUpCutscene", "DapUpCutsceneDone" });

            long route = 0;
            if (c.Routes.Length > 0) route = c.Routes.FirstOrDefault(r => Logic.Has(r));
            if (Touring && c.Routes.Length > 0) route = c.Routes[0]; // Measure
            if (route == Item.RouteRyan) on(new[] { "suggested_ryan_to_conrad", "ryan_romanced" });
            if (route == Item.RouteConrad) on(new[] { "conrad_romanced" });
            if (route == Item.RouteBoth || route == Item.RouteAlexander) on(new[] { "suggested_ryan_to_conrad", "ryan_conrad_romanced" });
            // Scenes of the levels before are already seen, or the game starts them again.
            if (level >= 12 && f["ryan_conrad_romanced"]) on(new[] { "ryan_conrad_sex_scene", "finished_watching_conrad_ryan_sex_scene" });
            if (level >= 14 && f["ryan_romanced"]) on(new[] { "ryan_sex_scene", "finished_watching_ryan_sex_scene" });
            if (level >= 15 && f["conrad_romanced"]) on(new[] { "conrad_sex_scene", "finished_watching_conrad_sex_scene" });

            if (level >= 9 && Logic.Options.Adult) on(new[] { "conrad_used_mount_3", "conrad_jerked_off_3" });
            if (MountReady(c)) on(MountFlags);
            f["DiscardedShoe"] = Logic.Has(Item.PhoenixFeather);
            f["HasPhoenixFeather"] = Run.IsDone(Loc.StoreFeather);
            f["DeliveredMountFrame"] = level != GameData.MountLevel && CratesToShow() > 0;
            return f;
        }

        // ------------------------------------------------------------ start

        private void Launch(LevelCase c)
        {
            if (!Active || (!Touring && !Logic.IsOpen(c))) return;
            CloseWindow();
            LeaveLevel();
            _case = c;
            _startFlags = FlagsFor(c);
            _jumped = _levelLoaded = false;
            _menuAt = -1f;
            SetPhase(Phase.Launching);
            Log("Launch " + c.Name + " (level " + c.Level + "), flags on: " + string.Join(", ", _startFlags.Where(x => x.Value).Select(x => x.Key).ToArray()));
            try { G.CallStatic("WalkNWash.Flags.Flags", "ClearAll"); } catch (Exception e) { Log("ClearAll: " + G.Inner(e)); }
            LoadScene("PlayGame");
        }

        private void ApplyStartFlags() { foreach (var f in _startFlags) G.SetFlag(f.Key, f.Value); }
        private void SetPhase(Phase p) { if (_phase != p) Log("Phase: " + p); _phase = p; _phaseAt = Time.unscaledTime; _onTargetAt = -1f; }

        private void FlowSceneLoaded(string scene)
        {
            ClearLevelObjects();
            _menuChecked = false;
            if (scene == "PlayGame" && _phase == Phase.Launching) { _levelLoaded = true; _phaseAt = Time.unscaledTime; }
            else if (scene == "StartScene")
            {
                if (_phase != Phase.None) { LeaveLevel(); SetPhase(Phase.None); }
                _case = null;
                _windowOpen = Active && !Touring;
            }
            else if (scene.StartsWith("SexScene", StringComparison.Ordinal) && Active) SetPhase(Phase.Scene);
        }

        private void UpdateFlow()
        {
            if (_menuAt > 0f && Time.unscaledTime >= _menuAt) { _menuAt = -1f; LoadScene("StartScene"); return; }
            float age = Time.unscaledTime - _phaseAt;
            if (_phase == Phase.Leaving && age > 30f) { Log("The level did not close, back to the menu."); BackToMenu(0f); SetPhase(Phase.Leaving); }
            if ((_phase == Phase.Launching && _levelLoaded) || _phase == Phase.Playing || _phase == Phase.Scene) CheckGameMenu(age);
            if (_phase != Phase.Launching || !_levelLoaded || G.State == null) return;

            if (G.LevelIndex == _case.Level - 1)
            {
                if (_onTargetAt < 0f) { _onTargetAt = Time.unscaledTime; return; }
                if (Time.unscaledTime - _onTargetAt < 0.5f) return;
                ApplyStartFlagsOnce();
                if (Touring) { SetPhase(Phase.Measuring); return; } // Measure
                SetPhase(Phase.Playing);
                StartSignals();
                Log("Level " + _case.Level + " is running, state " + G.DragonState);
                Run.Check(Loc.Case(_case, Loc.Started));
                return;
            }
            _onTargetAt = -1f;
            if (age > 1.5f && !_jumped)
            {
                // The confirmed way of the test mod: go to the level before, then skip it.
                _jumped = true;
                Log("Level index is " + G.LevelIndex + ", jump to " + _case.Level);
                ApplyStartFlags();
                G.CallStatic(G.StateName, "SetLevel", _case.Level - 2);
                G.CallStatic(G.StateName, "SkipLevel");
            }
            else if (age > 20f) { Toast(Lang.T("load_failed"), 8f); Log("Launch failed, level index " + G.LevelIndex); BackToMenu(0f); SetPhase(Phase.Leaving); }
        }

        // The game sets its own flags at the start of the level (level_1, DapUpCutscene...): only repair what we need on.
        private void ApplyStartFlagsOnce() { foreach (var f in _startFlags) if (f.Value && !G.Flag(f.Key)) G.SetFlag(f.Key, true); }

        // ------------------------------------------------------------ end

        private void LevelCompleted()
        {
            Log("Level completed: " + _case.Name);
            // The scene of Alexander asks for the item of his route.
            if (_case.Id == 22 && !Logic.Has(Item.RouteAlexander)) G.SetFlag("alexander_romanced", false);
            Run.CompleteLevel(_case);
            Toast(Lang.T("level_done"));
        }

        private void BackToMenu(float delay) { _menuAt = Time.unscaledTime + Mathf.Max(0.05f, delay); }

        private void LeaveLevel()
        {
            RestoreEffects();
            RestoreHidden();
            if (_windowPaused) CloseWindow();
            _curtain = false;
        }

        /// <summary>Asks the game to load a scene.</summary>
        private void LoadScene(string scene)
        {
            Log("Load scene " + scene);
            _ownLoad = true;
            try
            {
                Type loader = G.Find("SceneLoader"), description = G.Find("SceneLoader+SceneLoadDescrption");
                object d = Activator.CreateInstance(description);
                description.GetField("sceneNameOrKey", G.Any).SetValue(d, scene);
                description.GetField("mode", G.Any).SetValue(d, LoadSceneMode.Single);
                loader.GetMethod("LoadScene", G.Any).Invoke(null, new[] { d });
            }
            catch (Exception e) { Log("SceneLoader failed (" + G.Inner(e) + "), using SceneManager"); SceneManager.LoadScene(scene); }
            finally { _ownLoad = false; }
        }

        // ------------------------------------------------------------ patches of the flow

        public static bool NextLevelPrefix()
        {
            Client c = _self;
            if (!c.Active || c._phase == Phase.Launching) return true;
            c.Log("NextLevel at level " + (G.LevelIndex + 1) + ", phase " + c._phase);
            if (c._phase != Phase.Playing) return false;
            c.LeaveLevel();
            c.SetPhase(Phase.Leaving);
            return true; // the game decides now: a scene, or the next level (stopped below)
        }

        public static bool StartCurrentLevelPrefix()
        {
            Client c = _self;
            if (!c.Active || c._phase != Phase.Leaving) return true;
            c.BackToMenu(0.2f);
            return false;
        }

        public static bool LoadScenePrefix(object[] __args)
        {
            Client c = _self;
            if (!c.Active || c._ownLoad || __args == null || __args.Length == 0) return true;
            string scene = Convert.ToString(G.Get(__args[0], "sceneNameOrKey"));
            c.Log("The game loads " + scene + ", phase " + c._phase);
            if (scene.StartsWith("SexScene", StringComparison.Ordinal))
            {
                Ending ending = Ending.All.FirstOrDefault(e => e.Scene == scene);
                if (ending != null && c._case != null && ending.CaseId == c._case.Id && c._phase != Phase.Launching)
                {
                    c.Log("Ending seen: " + ending.Key);
                    c.Run.SeeEnding(ending.Key);
                }
                if (c.Run.Options.Adult && c._phase != Phase.Launching) return true;
                c._curtain = true;      // the scene is skipped, the ending still counts
                c.BackToMenu(0.2f);
                return false;
            }
            if (scene == "PlayGame" || scene == "EndScene")
            {
                c.SetPhase(Phase.Leaving);
                c.BackToMenu(0.2f);
                return false;
            }
            return true;
        }

        // The run never touches the saves of the game.
        public static bool NoSavePrefix() { return !_self.Active; }

        public static void SaveLoadPostfix(ref object __result)
        {
            Client c = _self;
            if (!c.Active || c._phase != Phase.Launching) return;
            try
            {
                Type t = G.Find("SaveManager+SaveData");
                object data = Activator.CreateInstance(t);
                t.GetField("levelIndex", G.Any).SetValue(data, c._case.Level - 1);
                foreach (string name in new[] { "boolFlags", "stringFlags" })
                {
                    FieldInfo field = t.GetField(name, G.Any);
                    var map = (IDictionary)Activator.CreateInstance(field.FieldType);
                    if (name == "boolFlags") foreach (var f in c._startFlags) map[f.Key] = f.Value;
                    field.SetValue(data, map);
                }
                __result = data;
                if (c.Rate("saveload", 5f)) c.Log("Save data of the run given to the game.");
            }
            catch (Exception e) { c.Log("Save data: " + G.Inner(e)); }
        }

        // ------------------------------------------------------------ menu of the game

        // After our own load, the game must be in its "unpaused" menu, or the player cannot move.
        private void CheckGameMenu(float age)
        {
            if (_menuChecked || age < 1f) return;
            _menuChecked = true;
            try
            {
                object manager = G.GetStatic("MenuManager", "_instance");
                object current = G.Get(manager, "_currentMenu");
                string type = current != null ? current.GetType().Name : "none";
                Log("Menu of the game: " + type + " " + G.Name(current));
                if (type == "MenuUnpaused" || type == "MenuPause" || _phase == Phase.Scene) return;
                Component target = G.InScene("MenuUnpaused").FirstOrDefault() ?? Resources.FindObjectsOfTypeAll(G.Find("MenuUnpaused")).OfType<Component>().FirstOrDefault();
                if (manager == null || target == null) { Log("Menu of the game: MenuUnpaused not found"); return; }
                if (current != null) G.Method(current.GetType(), "Hide").Invoke(current, null);
                Type transition = G.Find("MenuResponseTransition");
                object t = FormatterServices.GetUninitializedObject(transition);
                G.Set(t, "destination", target.name); G.Set(t, "reason", "Archipelago");
                G.Set(manager, "_currentMenu", target);
                G.Method(target.GetType(), "Show", transition).Invoke(target, new[] { t });
                Log("Menu of the game: MenuUnpaused shown");
            }
            catch (Exception e) { Log("Menu of the game: " + G.Inner(e)); }
        }
    }
}
