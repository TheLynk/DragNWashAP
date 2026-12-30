using System;
using System.Collections.Generic;
using System.Globalization;

namespace DnWArchipelago.Core
{
    /// <summary>The options of the player, read from slot_data.</summary>
    public sealed class SlotOptions
    {
        public string WorldVersion = "";
        public Goal Goal;
        public int LevelsRequired = 10, SpecificRoute, StartingDragon, CleanChecks = 1, CleanPercentStep = 10;
        public bool IndividualLevels, ZonesPerDragon, SplitPaws, SpongePerDragon, UpgradesPerSponge;
        public bool PosesPerDragon, PicnicItems, Adult, AdultPerDragon, SplitMount, CensoredNames = true, DeathLink;

        public static SlotOptions Parse(IDictionary<string, object> d)
        {
            var o = new SlotOptions();
            object v;
            if (d.TryGetValue("world_version", out v) && v != null) o.WorldVersion = v.ToString();
            o.Goal = (Goal)Int(d, "goal", 0);
            o.LevelsRequired = Int(d, "levels_required", 10);
            o.SpecificRoute = Int(d, "specific_route", 0);
            o.StartingDragon = Int(d, "starting_dragon", 0);
            o.CleanChecks = Int(d, "clean_checks", 1);
            o.CleanPercentStep = Int(d, "clean_percent_step", 10);
            o.IndividualLevels = Int(d, "level_unlock", 0) == 1;
            o.ZonesPerDragon = Int(d, "zone_unlock", 0) == 1;
            o.SplitPaws = Int(d, "paw_unlock", 0) == 1;
            o.SpongePerDragon = Int(d, "sponge_unlock", 0) == 1;
            o.UpgradesPerSponge = Int(d, "sponge_upgrades", 0) == 1;
            o.PosesPerDragon = Int(d, "pose_checks", 0) == 1;
            o.PicnicItems = Int(d, "picnic_items", 0) == 1;
            o.Adult = Int(d, "adult_content", 0) == 1;
            o.AdultPerDragon = Int(d, "adult_unlock", 0) == 1;
            o.SplitMount = Int(d, "mount_unlock", 0) == 1;
            o.CensoredNames = Int(d, "censored_names", 1) == 1;
            o.DeathLink = Int(d, "death_link", 0) == 1;
            return o;
        }

        private static int Int(IDictionary<string, object> d, string key, int fallback)
        {
            object v;
            if (!d.TryGetValue(key, out v) || v == null) return fallback;
            if (v is bool) return (bool)v ? 1 : 0;
            string s = Convert.ToString(v, CultureInfo.InvariantCulture);
            int n;
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return n;
            return string.Equals(s, "true", StringComparison.OrdinalIgnoreCase) ? 1 : string.Equals(s, "false", StringComparison.OrdinalIgnoreCase) ? 0 : fallback;
        }
    }
}
