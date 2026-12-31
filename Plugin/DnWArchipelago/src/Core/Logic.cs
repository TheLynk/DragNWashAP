// The rules of the world. Must match APWorld/dragnwash/rules.py (tests/compare_logic.py compares both).
using System;
using System.Collections.Generic;
using System.Linq;

namespace DnWArchipelago.Core
{
    public sealed class Logic
    {
        public readonly SlotOptions Options;
        private readonly Func<long, int> _count;
        private readonly LevelCase[] _cases;

        /// <param name="count">Number of copies received of an item ID.</param>
        public Logic(SlotOptions options, Func<long, int> count)
        {
            Options = options;
            _count = count;
            _cases = GameData.Cases.Where(c => c.Level != GameData.MountLevel || options.Adult).ToArray();
        }

        /// <summary>The level (case ID) whose bar is full in the game now, or 0. It can be finished, whatever the rules say.</summary>
        public int FullBarCase;

        /// <summary>The level (case ID) where the game asks to talk now, or 0. The middle dialogue is possible, whatever the rules say.</summary>
        public int TalkCase;

        public IList<LevelCase> Cases { get { return _cases; } }

        // ------------------------------------------------------------ items

        public int Count(long id) { return _count(id); }
        public bool Has(long id, int n = 1) { return _count(id) >= n; }

        private bool Need(ICollection<long> missing, long id, int n = 1)
        {
            if (_count(id) >= n) return true;
            if (missing != null && !missing.Contains(id)) missing.Add(id);
            return false;
        }

        public long SpongeItem(int dragon) { return Options.SpongePerDragon ? Item.Sponge + 1 + dragon : Item.Sponge; }

        public long ZoneItem(Zone zone, int dragon)
        {
            long id;
            switch (zone)
            {
                case Zone.Head: id = Item.ZoneHead; break;
                case Zone.Belly: id = Item.ZoneBelly; break;
                case Zone.Tail: id = Item.ZoneTail; break;
                default: id = Options.SplitPaws ? Item.ZoneFrontLeft + Array.IndexOf(GameData.SinglePaws, zone) : Item.ZonePaws; break;
            }
            return Options.ZonesPerDragon ? id + 10 * (dragon + 1) : id;
        }

        /// <summary>first: Item.Trust, Item.Stand or Item.Sleeve.</summary>
        public long AdultItem(long first, int dragon)
        {
            return first + (Options.CensoredNames ? 0 : 1) + (Options.AdultPerDragon ? 10 * (dragon + 1) : 0);
        }

        public int Upgrade(long first, int dragon) { return Count(Options.UpgradesPerSponge ? first + 10 * (dragon + 1) : first); }

        public bool HasZone(Zone zone, int dragon) { return Has(ZoneItem(zone, dragon)); }
        public bool HasWaterSource { get { return Has(Item.Faucet) || Has(Item.WaterGun); } }
        public int TrustLevel(int dragon) { return Options.Adult ? Count(AdultItem(Item.Trust, dragon)) : 0; }
        public bool HasStand(int dragon) { return Options.Adult && Has(AdultItem(Item.Stand, dragon)); }
        public bool HasFullMount(int dragon) { return HasStand(dragon) && (!Options.SplitMount || Has(AdultItem(Item.Sleeve, dragon))); }

        // ------------------------------------------------------------ rules

        public bool IsOpen(LevelCase c, ICollection<long> missing = null)
        {
            bool ok = true;
            bool startsHere = c.Dragon == Options.StartingDragon;
            if (Options.IndividualLevels)
            {
                if (!(startsHere && c.Number == 1)) ok &= Need(missing, Item.LevelUnlock + 10 * c.Dragon + c.Number - 1);
            }
            else
            {
                int index = _cases.Where(x => x.Dragon == c.Dragon).Select(x => x.Number).Distinct().Count(n => n < c.Number);
                int count = index + (startsHere ? 0 : 1);
                if (count > 0) ok &= Need(missing, Item.ProgressiveLevel + c.Dragon, count);
            }
            if (c.Routes.Length > 0 && !c.Routes.Any(r => Has(r)))
            {
                ok = false;
                if (missing != null) missing.Add(c.Routes[0]);
            }
            return ok;
        }

        private bool Soap(int dragon, ICollection<long> missing)
        {
            bool ok = Need(missing, SpongeItem(dragon)) & Need(missing, Item.Bucket);
            if (!HasWaterSource) ok = Need(missing, Item.Faucet);
            return ok;
        }

        private bool TaskTool(LevelCase c, ICollection<long> missing)
        {
            if (c.Level == GameData.StickLevel || c.Level == GameData.BootLevel) return Need(missing, Item.TrashCan);
            return c.Level != GameData.WoundLevel || Need(missing, Item.Medkit);
        }

        private bool Wash(LevelCase c, Zone zones, ICollection<long> missing)
        {
            bool ok = Need(missing, Item.Gate) & Soap(c.Dragon, missing) & TaskTool(c, missing);
            foreach (Zone z in GameData.BodyParts) if ((zones & z) != 0) ok &= Need(missing, ZoneItem(z, c.Dragon));
            return ok;
        }

        // The middle dialogue opens at 50 %: any zones with enough of the dirt are fine.
        private bool HalfWash(LevelCase c, ICollection<long> missing)
        {
            int[] dirt;
            if (!GameData.Dirt.TryGetValue(c.Id, out dirt)) return Wash(c, c.NeededZones, missing);
            int have = 0;
            Zone hidden = GameData.HiddenZones(c.Id, Options.Adult);
            for (int i = 0; i < dirt.Length; i++) if (dirt[i] > 0 && (hidden & GameData.BodyParts[i]) == 0 && HasZone(GameData.BodyParts[i], c.Dragon)) have += dirt[i];
            int percent;
            if (!GameData.MiddleDirtPercentTask.TryGetValue(c.Id, out percent)) percent = GameData.MiddleDirtPercent;
            bool enough = 100 * have >= percent * dirt.Sum();
            return Wash(c, enough ? Zone.None : c.NeededZones, missing);
        }

        private bool Trust(int dragon, int n, ICollection<long> missing) { return Need(missing, AdultItem(Item.Trust, dragon), n); }

        private bool FullMount(int dragon, ICollection<long> missing)
        {
            return Need(missing, AdultItem(Item.Stand, dragon)) & (!Options.SplitMount || Need(missing, AdultItem(Item.Sleeve, dragon)));
        }

        private bool Food(int food, ICollection<long> missing) { return Need(missing, Item.Gate) & (!Options.PicnicItems || Need(missing, Item.PicnicEgg + food)); }

        public bool CanComplete(LevelCase c, ICollection<long> missing = null)
        {
            if (c.Level == GameData.MountLevel) return Need(missing, Item.Gate) & FullMount(c.Dragon, missing) & Trust(c.Dragon, 3, missing);
            if (c.Level == GameData.PicnicLevel) return Food(0, missing) & Food(1, missing) & Food(2, missing) & Food(3, missing);
            // The game removes the last dirt itself while the player rinses, so the small zones are not needed.
            int[] dirt;
            bool enough = false;
            if (GameData.Dirt.TryGetValue(c.Id, out dirt))
            {
                int have = 0;
                for (int i = 0; i < dirt.Length; i++) if (dirt[i] > 0 && HasZone(GameData.BodyParts[i], c.Dragon)) have += dirt[i];
                int percent;
                if (!GameData.FinishDirtPercentSeen.TryGetValue(c.Id, out percent)) percent = GameData.FinishDirtPercent;
                enough = 100 * have >= percent * dirt.Sum();
            }
            return Wash(c, enough ? Zone.None : c.Zones, missing) & Need(missing, Item.WaterGun);
        }

        /// <summary>True when the items allow this check, from any open level.</summary>
        public bool CanReach(long location)
        {
            if (location < 30000) return Clean(location, true, null);
            if (location < 40000) return CaseCheck(location, true, null);
            return RunCheck(location, null);
        }

        /// <summary>True when the items allow this check in this level. The level must be open.</summary>
        public bool CanDoIn(LevelCase c, long location, ICollection<long> missing = null)
        {
            if (c.Id == FullBarCase && (location == Loc.Case(c, Loc.Completed) || location == Loc.Case(c, Loc.Ending))) return true;
            if (c.Id == TalkCase && location == Loc.Case(c, Loc.Middle)) return true;
            if (location < 30000) return Clean(location, false, missing);
            if (location < 40000) return CaseCheck(location, false, missing);
            return RunCheck(location, c, missing);
        }

        private bool Clean(long location, bool checkOpen, ICollection<long> missing)
        {
            LevelCase c = GameData.CaseById((int)(location / 1000));
            if (c == null || (checkOpen && !IsOpen(c))) return false;
            int zoneId = (int)(location / 100 % 10);
            Zone zones = zoneId == 0 ? c.NeededZones : zoneId == GameData.GroupedPawsId ? c.Zones & Zone.Paws : GameData.ZoneIds.First(z => z.Value == zoneId).Key;
            return Wash(c, zones, missing);
        }

        private bool CaseCheck(long location, bool checkOpen, ICollection<long> missing)
        {
            LevelCase c = GameData.CaseById((int)(location - 30000) / 100);
            int offset = (int)(location % 100);
            if (c == null || (checkOpen && !IsOpen(c))) return false;
            switch (offset)
            {
                case Loc.Started: return true;
                case Loc.Completed: case Loc.Ending: return CanComplete(c, missing);
                case Loc.Intro: case Loc.SimpleDialogue: return c.Level != GameData.MountLevel || FullMount(c.Dragon, missing);
                case Loc.Middle: return HalfWash(c, missing);
                case Loc.Finish: case Loc.Finish + 1:
                    return Need(missing, Item.Gate) & Trust(c.Dragon, 3, missing) & (c.Level != GameData.MountLevel || FullMount(c.Dragon, missing));
                case Loc.MountUsed: case Loc.MountUsed + 1:
                    return Need(missing, Item.Gate) & FullMount(c.Dragon, missing) & Trust(c.Dragon, 2, missing);
            }
            if (offset == Loc.CaseMusic) return Need(missing, Item.Jukebox);
            if (offset >= Loc.CaseOutlets && offset < Loc.CaseOutlets + 9)
            {
                int action = (offset - Loc.CaseOutlets) % 3;
                return action == 0 || (action == 1 ? Need(missing, SpongeItem(c.Dragon)) : Soap(c.Dragon, missing));
            }
            if (offset >= Loc.CasePoses && offset < Loc.CaseMusic) return Need(missing, Item.Gate) & (offset != Loc.CaseFace || Need(missing, Item.WaterGun));
            if (c.Level == GameData.MountLevel) return Need(missing, AdultItem(Item.Stand, c.Dragon));
            if (c.Level == GameData.QuestionLevel) return HalfWash(c, missing);
            if (c.Level == GameData.PicnicLevel) return offset == Loc.Basket ? Need(missing, Item.Gate) : Food(offset - Loc.Foods, missing);
            return Need(missing, Item.Gate) & TaskTool(c, missing);
        }

        // Is there a level where this is possible? here: only this level, null: any open level.
        private bool InLevel(LevelCase here, Func<LevelCase, bool> test) { return here != null ? test(here) : _cases.Any(c => test(c) && IsOpen(c)); }

        private bool RunCheck(long location, LevelCase here, ICollection<long> missing = null)
        {
            if (location == Loc.Music) return Need(missing, Item.Jukebox);
            if (location == Loc.GateButton) return Need(missing, Item.Gate);
            if (location == Loc.Crates || location == Loc.Crates + 1) return Need(missing, Item.Crate, (int)(location - Loc.Crates) + 1) & Need(missing, Item.Crowbar);
            if (location == Loc.StoreFeather) return Need(missing, Item.PhoenixFeather) & Need(missing, Item.TrashCan);
            if (location == Loc.Sit) return InLevel(here, c => c.Dragon == Dragons.Alexander && c.AcceptsTouch) && Need(missing, Item.Gate);
            if (location >= Loc.Outlets && location < Loc.Outlets + 9)
            {
                int action = (int)(location - Loc.Outlets) % 3;
                if (action == 0) return true;
                if (!Options.SpongePerDragon && here == null) return action == 1 ? Need(missing, SpongeItem(0)) : Soap(0, missing);
                // The world counts a dragon with its own sponge only in a level where it can be touched.
                return InLevel(here, c => (here != null || c.AcceptsTouch) && (action == 1 ? Need(missing, SpongeItem(c.Dragon)) : Soap(c.Dragon, missing)));
            }
            if (location >= Loc.Poses && location < Loc.Poses + 7)
            {
                int pose = (int)(location - Loc.Poses);
                return InLevel(here, c => c.AcceptsTouch && GameData.HasPose(c.Dragon, pose)) && Need(missing, Item.Gate);
            }
            int dragon = (int)(location / 1000) - 41, offset = (int)(location % 1000);
            if (dragon < 0 || dragon > 2) return false;
            if (offset == Loc.FaceSprayed) return InLevel(here, c => c.Dragon == dragon && c.HasWash) && Need(missing, Item.Gate) & Need(missing, Item.WaterGun);
            if (offset >= Loc.IntimateTouched)
                return InLevel(here, c => c.Dragon == dragon && c.HasWash && c.AdultTouch) && Need(missing, Item.Gate) & (offset < Loc.IntimateSprayed || Need(missing, Item.WaterGun));
            return InLevel(here, c => c.Dragon == dragon && c.AcceptsTouch) && Need(missing, Item.Gate);
        }

        /// <summary>Does this check belong to this level? The checks of the run and of the dragon count too, when the level allows them.</summary>
        public bool BelongsTo(LevelCase c, long location)
        {
            if (location < 30000) return location / 1000 == c.Id;
            if (location < 40000) return (location - 30000) / 100 == c.Id;
            if (location >= 41000)
            {
                if (location / 1000 - 41 != c.Dragon) return false;
                int offset = (int)(location % 1000);
                if (offset == Loc.FaceSprayed) return c.HasWash;
                if (offset >= Loc.IntimateTouched) return c.HasWash && c.AdultTouch;
                return c.AcceptsTouch;
            }
            if (location == Loc.Sit) return c.Dragon == Dragons.Alexander && c.AcceptsTouch;
            if (location >= Loc.Poses) return c.AcceptsTouch && GameData.HasPose(c.Dragon, (int)(location - Loc.Poses));
            return true;
        }
    }
}
