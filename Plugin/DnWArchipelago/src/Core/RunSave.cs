using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace DnWArchipelago.Core
{
    /// <summary>What the mod keeps for one run (one seed and one slot). The save of the game is never used.</summary>
    public sealed class RunSave
    {
        public string Seed = "", Slot = "";
        public HashSet<long> Checked = new HashSet<long>();
        public HashSet<string> Endings = new HashSet<string>();
        public int ProcessedItems;      // refills and traps before this index were already used
        public int PendingRefills;
        public bool GoalSent;

        [JsonIgnore] public string FilePath;
        [JsonIgnore] public bool Dirty;

        public static RunSave Open(string folder, string seed, string slot)
        {
            string path = Path.Combine(folder, "AP_" + Safe(seed) + "_" + Safe(slot) + ".json");
            RunSave save = null;
            foreach (string p in new[] { path, path + ".bak" })
            {
                if (save != null || !File.Exists(p)) continue;
                try { save = JsonConvert.DeserializeObject<RunSave>(File.ReadAllText(p)); } catch (Exception) { }
            }
            if (save == null) save = new RunSave { Seed = seed, Slot = slot, Dirty = true };
            save.FilePath = path;
            return save;
        }

        public void Write()
        {
            if (FilePath == null) return;
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            string temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonConvert.SerializeObject(this, Formatting.Indented));
            if (File.Exists(FilePath)) File.Copy(FilePath, FilePath + ".bak", true);
            File.Copy(temp, FilePath, true);
            File.Delete(temp);
            Dirty = false;
        }

        private static string Safe(string s)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s.Replace('/', '_').Replace('\\', '_').Replace(':', '_').Replace('?', '_').Replace('*', '_');
        }
    }
}
