using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using DnWArchipelago.Core;
using DnWModLoader.Config;
using UnityEngine;

namespace DnWArchipelago.Game
{
    /// <summary>The mod in the game. Main thread only. The class is split in files by subject.</summary>
    internal sealed partial class Client
    {
        private static Client _self;            // for the Harmony patches
        private readonly ArchipelagoMod _mod;
        private readonly string _folder, _logPath;
        private readonly ApConnection _ap;
        private readonly List<LogLine> _lines = new List<LogLine>();
        private readonly ConfigEntry<string> _host, _slot, _password, _menuKey, _language;
        private readonly ConfigEntry<int> _chatLines, _zoneFull;
        private readonly ConfigEntry<bool> _showChat, _showCounter, _showPercent, _showLocked, _background;
        private string _scene = "", _toast;
        private float _toastUntil, _nextLanguage;
        private bool _patched;

        private Run Run { get { return _ap.Run; } }
        private Logic Logic { get { return _ap.Run.Logic; } }

        public Client(ArchipelagoMod mod)
        {
            _self = this;
            _mod = mod;
            _folder = mod.Directory ?? ".";
            _logPath = Path.Combine(_folder, "archipelago-log.txt");
            try
            {
                string previous = Path.Combine(_folder, "archipelago-log-previous.txt");
                if (File.Exists(previous)) File.Delete(previous);
                if (File.Exists(_logPath)) File.Move(_logPath, previous);
            }
            catch (Exception) { }
            Log("=== DnW Archipelago " + ArchipelagoMod.Version + ", game " + Application.version + ", Unity " + Application.unityVersion);

            _host = mod.Config.Bind("Connection", "Server", "archipelago.gg:38281", "Address and port of the Archipelago server.");
            _slot = mod.Config.Bind("Connection", "SlotName", "", "Your name in the Archipelago game.");
            _password = mod.Config.Bind("Connection", "Password", "", "Password of the room. Empty = no password.");
            _menuKey = mod.Config.Bind("Interface", "WindowKey", "f1", "Opens the Archipelago window during a level (Input System name, for example f1).");
            _showChat = mod.Config.Bind("Interface", "ShowLog", true, "Shows the Archipelago messages at the bottom left (read only).");
            _chatLines = mod.Config.Bind("Interface", "LogLines", 8, "Number of messages at the bottom left.");
            _showCounter = mod.Config.Bind("Interface", "ShowCounter", true, "Shows the checks left in this level at the top right.");
            _showPercent = mod.Config.Bind("Interface", "ShowCleanPercent", true, "Shows the percentage on the clean bar of the game.");
            _showLocked = mod.Config.Bind("Interface", "GreyLockedZones", true, "During the wash, the locked zones of the dragon are grey.");
            _background = mod.Config.Bind("Interface", "RunInBackground", true, "The game keeps running when its window loses the focus.");
            _language = mod.Config.Bind("Interface", "Language", "auto", "auto = the language of DragNWashLocalization, or English. Or en, fr...");
            _zoneFull = mod.Config.Bind("Checks", "ZoneCleanPercent", 80, "Measured clean percentage of a zone that counts as 100 %.");

            Lang.Init(Path.Combine(_folder, "lang"));
            UpdateLanguage();
            _uiHost = _host.Value; _uiSlot = _slot.Value; _uiPassword = _password.Value;

            string saves = Path.Combine(Application.persistentDataPath, "Archipelago");
            Log("Saves: " + saves);
            _ap = new ApConnection(saves);
            _ap.Diagnostic += Log;
            _ap.Message += AddLine;
            _ap.RunStarted += OnRunStarted;
            _ap.Death += from => { Toast(Lang.T("death", from)); _deathWaiting = true; };
            mod.Logger.Info("DnW Archipelago " + ArchipelagoMod.Version + " ready. Log: " + _logPath);
        }

        private void AddLine(LogLine line)
        {
            _lines.Add(line);
            if (_lines.Count > 200) _lines.RemoveAt(0);
            _scrollToEnd = true;
            Log("AP: " + line.Plain);
        }

        private void OnRunStarted(Run run)
        {
            run.ItemReceived += OnItem;
            run.ChecksMade += ids => Log("Checks: " + string.Join(", ", ids.Select(id => Lang.LocationName(id)).ToArray()));
            run.GoalReached += () => { if (!_goalShown) { _goalShown = true; Toast(Lang.T("goal_done"), 10f); } };
            _goalShown = run.Save.GoalSent;
            _traps.Clear();
            _selected = null;
        }
        private bool _goalShown;

        public void SceneLoaded(string scene)
        {
            _scene = scene;
            Log("Scene: " + scene);
            FlowSceneLoaded(scene);
        }

        public void Update()
        {
            if (!_patched && G.Find(G.StateName) != null) { _patched = true; ApplyPatches(); }
            if (Time.unscaledTime >= _nextLanguage)
            {
                _nextLanguage = Time.unscaledTime + 2f;
                UpdateLanguage();
                if (_background.Value && !Application.runInBackground) { Application.runInBackground = true; Log("The game keeps running in the background."); }
            }
            _ap.Pump();
            UpdateUi();
            UpdateFlow();
            UpdateTour(); // Measure
            Safe("scene", WatchScene); // SceneTest
            if (_phase != Phase.Playing || Run == null) return;
            KeepLockedZones();
            Safe("bar", FinishBar);
            UpdateSignals();
            if (_phase == Phase.Playing) { UpdateLocks(); UpdateEffects(); }
        }

        public void Quit() { _ap.Disconnect(); Log("=== Stopped"); }

        /// <summary>True while an Archipelago run is loaded, also when the server is away.</summary>
        private bool Active { get { return Run != null; } }

        // ------------------------------------------------------------ helpers

        private void Toast(string text, float seconds = 4f) { _toast = text; _toastUntil = Time.unscaledTime + seconds; }

        private readonly Dictionary<string, float> _rates = new Dictionary<string, float>();
        private bool Rate(string key, float seconds)
        {
            float next;
            if (_rates.TryGetValue(key, out next) && Time.unscaledTime < next) return false;
            _rates[key] = Time.unscaledTime + seconds;
            return true;
        }

        public void Log(string text)
        {
            try { File.AppendAllText(_logPath, DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "  " + text + Environment.NewLine); } catch (Exception) { }
        }

        // The language of DragNWashLocalization (com.tomxv.dragnwash.localization), when it is there.
        private void UpdateLanguage()
        {
            string wanted = (_language.Value ?? "auto").Trim();
            if (wanted.Length > 0 && !wanted.Equals("auto", StringComparison.OrdinalIgnoreCase)) { Lang.Use(wanted); return; }
            string found = "en";
            try
            {
                var plugins = G.GetStatic("BepInEx.Bootstrap.Chainloader", "PluginInfos") as System.Collections.IDictionary;
                object info = plugins != null && plugins.Contains("com.tomxv.dragnwash.localization") ? plugins["com.tomxv.dragnwash.localization"] : null;
                var config = G.Get(G.Get(info, "Instance"), "Config") as System.Collections.IEnumerable;
                if (config != null)
                    foreach (object pair in config)
                    {
                        object key = G.Get(pair, "Key");
                        if (Convert.ToString(G.Get(key, "Section")) != "General" || Convert.ToString(G.Get(key, "Key")) != "TargetLocale") continue;
                        string value = Convert.ToString(G.Get(G.Get(pair, "Value"), "BoxedValue"));
                        if (value.Length > 0) found = value;
                    }
            }
            catch (Exception e) { if (Rate("lang", 9999f)) Log("Language: " + G.Inner(e)); }
            Lang.Use(found);
        }
    }
}
