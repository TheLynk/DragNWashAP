using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace DnWArchipelago.Core
{
    /// <summary>Texts of the mod, from lang/*.json. English is used when a text is missing.</summary>
    public static class Lang
    {
        private sealed class File_
        {
            public Dictionary<string, string> texts = new Dictionary<string, string>();
            public Dictionary<string, string> items = new Dictionary<string, string>();
            public Dictionary<string, string> locations = new Dictionary<string, string>();
            public Dictionary<string, string> zones = new Dictionary<string, string>();
            public Dictionary<string, string> cases = new Dictionary<string, string>();
        }

        private static string _folder;
        private static File_ _en = new File_(), _now = new File_();
        public static string Code { get; private set; }

        public static void Init(string folder) { _folder = folder; _en = Read("en") ?? new File_(); _now = _en; Code = "en"; }

        /// <summary>code: "fr", "fr-FR"... English when we have no file for it.</summary>
        public static void Use(string code)
        {
            code = (code ?? "en").Trim().ToLowerInvariant().Split('-', '_')[0];
            if (code.Length == 0 || code == Code) return;
            File_ f = code == "en" ? _en : Read(code);
            Code = f != null ? code : "en";
            _now = f ?? _en;
        }

        private static File_ Read(string code)
        {
            foreach (char c in code) if (!char.IsLetter(c)) return null;
            string path = Path.Combine(_folder ?? ".", code + ".json");
            try { return File.Exists(path) ? JsonConvert.DeserializeObject<File_>(File.ReadAllText(path)) : null; } catch (Exception) { return null; }
        }

        /// <summary>A text, or null when it does not exist.</summary>
        public static string Find(string key) { string s; return _now.texts.TryGetValue(key, out s) || _en.texts.TryGetValue(key, out s) ? s : null; }

        public static string T(string key, params object[] args)
        {
            string s;
            if (!_now.texts.TryGetValue(key, out s) && !_en.texts.TryGetValue(key, out s)) s = key;
            return args.Length == 0 ? s : string.Format(s, args);
        }

        public static string ItemName(long id, string fallback = null)
        {
            string s;
            string key = id.ToString();
            return _now.items.TryGetValue(key, out s) || _en.items.TryGetValue(key, out s) ? s : fallback ?? "#" + key;
        }

        public static string CaseName(LevelCase c) { string s; return _now.cases.TryGetValue(c.Id.ToString(), out s) ? s : c.Name; }

        public static string LocationName(long id, string fallback = null)
        {
            string s;
            if (id < 30000)
            {
                LevelCase c = GameData.CaseById((int)(id / 1000));
                if (c == null) return fallback ?? "#" + id;
                long zone = id / 100 % 10, percent = id % 100 + 1;
                string name = CaseName(c) + " - ";
                if (zone == 0) return name + T("clean_all", percent);
                string z;
                if (!_now.zones.TryGetValue(zone.ToString(), out z) && !_en.zones.TryGetValue(zone.ToString(), out z)) return fallback ?? "#" + id;
                return name + (percent == 100 ? T("clean_zone", z) : T("clean_zone_percent", z, percent));
            }
            string key = id.ToString();
            return _now.locations.TryGetValue(key, out s) || _en.locations.TryGetValue(key, out s) ? s : fallback ?? "#" + key;
        }
    }
}
