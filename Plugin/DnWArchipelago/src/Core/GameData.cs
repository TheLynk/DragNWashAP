// Static data of the Archipelago world. Must match APWorld/dragnwash/data.py, items.py and locations.py.
// This folder (Core) has no Unity code, so it can be tested without the game.
using System;
using System.Collections.Generic;
using System.Linq;

namespace DnWArchipelago.Core
{
    [Flags]
    public enum Zone
    {
        None = 0, Head = 1, Belly = 2, FrontLeft = 4, FrontRight = 8, BackLeft = 16, BackRight = 32, Tail = 64,
        FrontPaws = FrontLeft | FrontRight, BackPaws = BackLeft | BackRight, Paws = FrontPaws | BackPaws,
        All = Head | Belly | Paws | Tail
    }

    public static class Dragons
    {
        public const int Ryan = 0, Conrad = 1, Alexander = 2;
        public static readonly string[] Names = { "Ryan", "Conrad", "Alexander" };
    }

    /// <summary>One case of the level menu: a level, or one route version of a level.</summary>
    public sealed class LevelCase
    {
        public int Id, Level, Dragon, Number;
        public long[] Routes = new long[0]; // one of these items is needed
        public string Suffix = "";
        public Zone Zones, MinorZones;      // minor zones: dirty, but too small for a check
        public bool Finish, Mount, AdultTouch = true;

        public string LevelName { get { return Dragons.Names[Dragon] + " " + Number; } }
        public string Name { get { return Suffix.Length > 0 ? LevelName + " (" + Suffix + ")" : LevelName; } }
        public bool HasWash { get { return Zones != Zone.None; } }
        public bool AcceptsTouch { get { return HasWash || Level == GameData.PicnicLevel; } }
        public Zone NeededZones { get { return Zones | MinorZones; } }
    }

    public static class Item
    {
        public const long ProgressiveLevel = 1;   // + dragon
        public const long LevelUnlock = 11;       // + dragon * 10 + number - 1
        public const long RouteRyan = 41, RouteConrad = 42, RouteBoth = 43, RouteAlexander = 44;
        // Zones: base + (dragon + 1) * 10 with zone_unlock per_dragon
        public const long ZoneHead = 101, ZoneBelly = 102, ZoneTail = 103, ZonePaws = 104, ZoneFrontLeft = 105;
        public const long Sponge = 201;           // + dragon + 1 with per_dragon
        public const long SpongeSize = 301, SoapDuration = 302, ScrubSpeed = 303; // + (dragon + 1) * 10 with per_sponge
        public const long Trust = 401, Stand = 403, Sleeve = 405; // censored; + 1 = uncensored; + (dragon + 1) * 10
        public const long Bucket = 501, WaterGun = 502, Faucet = 503, Gate = 504, Jukebox = 505;
        public const long Ladder = 506, Crowbar = 507, Medkit = 508, TrashCan = 509;
        public const long Crate = 521, PhoenixFeather = 522;
        public const long PicnicEgg = 531, PicnicHam = 532, PicnicGrapes = 533, PicnicMelon = 534;
        public const long WaterPressure = 601, WalkSpeed = 602, JumpBoost = 603;
        public const long BucketRefill = 701;
        public const long TrapSneeze = 801, TrapHiddenSponge = 802, TrapFastMusic = 803, TrapStubborn = 804, TrapTeleport = 805, TrapWeather = 806;
        public static bool IsConsumable(long id) { return id == BucketRefill || (id >= TrapSneeze && id <= TrapWeather); }
    }

    public static class Loc
    {
        // Checks of a case: 30000 + case * 100 + offset
        public const int Started = 0, Completed = 1, Intro = 2, Middle = 3, Ending = 4, SimpleDialogue = 5;
        public const int Finish = 6, MountUsed = 8;     // + 1 = uncensored name
        public const int Sticks = 50, AllWounds = 50, Wounds = 51, Boots = 50, MountAssembled = 50, Questions = 50, Basket = 50, Foods = 51;
        // Checks of the run
        public const long Music = 40000, GateButton = 40001, Crates = 40002, StoreFeather = 40004, Sit = 40005, Outlets = 40010, Poses = 40020;
        // Checks of a dragon: 41000 + dragon * 1000 + offset
        public const int Touched = 20, Heart = 40, FaceSprayed = 41, IntimateTouched = 60, IntimateSprayed = 70;

        public static long Case(LevelCase c, int offset) { return 30000 + c.Id * 100 + offset; }
        public static long Case(int caseId, int offset) { return 30000 + caseId * 100 + offset; }
        public static long Dragon(int dragon, int offset) { return 41000 + dragon * 1000 + offset; }
        /// <summary>zoneId: 0 = whole dragon, else GameData.ZoneIds.</summary>
        public static long Clean(LevelCase c, int zoneId, int percent) { return c.Id * 1000 + zoneId * 100 + percent - 1; }
        public static long Outlet(int outlet, int action) { return Outlets + outlet * 3 + action; }
    }

    public static class Pose { public const int FrontLeft = 0, FrontRight = 1, BackLeft = 2, BackRight = 3, Tail = 4, Rolled = 5, HeadLowered = 6; }

    public static class GameData
    {
        public const string GameName = "Drag'n Wash";
        public const int StickLevel = 2, WoundLevel = 5, BootLevel = 6, MountLevel = 8, QuestionLevel = 9, PicnicLevel = 10;
        public const int Sticks = 6, Wounds = 5, Boots = 2;
        public const int GroupedPawsId = 4;

        /// <summary>Order of the "touched" checks.</summary>
        public static readonly Zone[] BodyParts = { Zone.Head, Zone.Belly, Zone.FrontLeft, Zone.FrontRight, Zone.BackLeft, Zone.BackRight, Zone.Tail };
        public static readonly Zone[] SinglePaws = { Zone.FrontLeft, Zone.FrontRight, Zone.BackLeft, Zone.BackRight };

        public static readonly Dictionary<Zone, int> ZoneIds = new Dictionary<Zone, int>
        {
            { Zone.Head, 1 }, { Zone.Belly, 3 }, { Zone.Tail, 5 },
            { Zone.FrontLeft, 6 }, { Zone.FrontRight, 7 }, { Zone.BackLeft, 8 }, { Zone.BackRight, 9 }
        };

        private static readonly long[] R = { Item.RouteRyan }, C = { Item.RouteConrad }, B = { Item.RouteBoth, Item.RouteAlexander };
        private static readonly long[] AnyRoute = { Item.RouteRyan, Item.RouteConrad, Item.RouteBoth, Item.RouteAlexander };
        private const string RyanRoute = "Ryan Route", ConradRoute = "Conrad Route", BothRoute = "Ryan + Conrad Route";
        private const Zone Z11 = Zone.Head | Zone.FrontPaws, Z14 = Zone.Head | Zone.Tail | Zone.Paws;

        public static readonly LevelCase[] Cases =
        {
            New(1, 1, 0, 1, Zone.Tail | Zone.Paws, Zone.Head | Zone.Belly),
            New(2, 2, 1, 1, Zone.Head | Zone.Tail | Zone.FrontPaws | Zone.BackLeft, finish: true),
            New(3, 3, 2, 1, Zone.Head | Zone.Belly | Zone.Tail | Zone.FrontPaws | Zone.BackLeft),
            New(4, 4, 0, 2, Zone.All),
            New(5, 5, 1, 2, Zone.All, adultTouch: false),
            New(6, 6, 2, 2, Zone.Head | Zone.Belly | Zone.BackPaws),
            New(7, 7, 0, 3, Zone.Head | Zone.FrontPaws),
            New(8, 8, 1, 3, Zone.None, finish: true, mount: true),
            New(9, 9, 2, 3, Zone.Head | Zone.Belly | Zone.Paws, finish: true),
            New(10, 10, 0, 4, Zone.None, finish: true, mount: true),
            New(11, 11, 1, 4, Z11, Zone.BackPaws, true, true, routes: R, suffix: RyanRoute),
            New(12, 11, 1, 4, Z11, Zone.BackPaws, true, true, routes: C, suffix: ConradRoute),
            New(13, 11, 1, 4, Z11, Zone.BackPaws, true, true, routes: B, suffix: BothRoute),
            New(14, 12, 2, 4, Zone.Head | Zone.Belly | Zone.FrontLeft, Zone.None, true, true, routes: AnyRoute),
            New(15, 13, 0, 5, Z11, Zone.Belly, true, true, routes: R, suffix: RyanRoute),
            New(16, 13, 0, 5, Z11, Zone.Belly, true, true, routes: C, suffix: ConradRoute),
            New(17, 13, 0, 5, Z11, Zone.Belly, true, true, routes: B, suffix: BothRoute),
            New(18, 14, 1, 5, Z14, Zone.None, true, true, routes: R, suffix: RyanRoute),
            New(19, 14, 1, 5, Z14, Zone.None, true, true, routes: C, suffix: ConradRoute),
            New(20, 14, 1, 5, Zone.Head | Zone.Belly | Zone.FrontLeft, Zone.Tail | Zone.FrontRight, true, true, routes: B, suffix: BothRoute),
            New(21, 15, 2, 5, Zone.All, Zone.None, true, true, routes: new[] { Item.RouteRyan, Item.RouteConrad }, suffix: "Ryan/Conrad Route"),
            New(22, 15, 2, 5, Zone.All, Zone.None, true, true, routes: B, suffix: BothRoute),
        };

        private static LevelCase New(int id, int level, int dragon, int number, Zone zones, Zone minor = Zone.None, bool finish = false, bool mount = false,
            bool adultTouch = true, long[] routes = null, string suffix = "")
        {
            return new LevelCase { Id = id, Level = level, Dragon = dragon, Number = number, Zones = zones, MinorZones = minor, Finish = finish, Mount = mount, AdultTouch = adultTouch, Routes = routes ?? new long[0], Suffix = suffix };
        }

        // Dirt of each zone at the start of the level, in the order of BodyParts. Same numbers as DIRT in data.py.
        private static readonly int[] D11 = { 1858, 0, 691, 856, 1, 1, 0 }, D13 = { 887, 9, 1738, 1785, 0, 0, 0 };
        private static readonly int[] D14 = { 893, 0, 225, 223, 214, 213, 106 }, D15 = { 328, 962, 105, 188, 296, 417, 1293 };
        public static readonly Dictionary<int, int[]> Dirt = new Dictionary<int, int[]>
        {
            { 1, new[] { 5, 2, 1809, 1871, 3035, 3170, 329 } }, { 2, new[] { 333, 0, 130, 161, 151, 0, 334 } },
            { 3, new[] { 7, 29, 13, 11, 17, 0, 37 } }, { 4, new[] { 203, 541, 61, 62, 97, 94, 81 } },
            { 5, new[] { 2459, 215, 396, 327, 466, 273, 1583 } }, { 6, new[] { 2, 1404, 0, 0, 54, 77, 0 } }, { 7, new[] { 644, 0, 375, 348, 0, 0, 0 } },
            { 9, new[] { 321, 24, 25, 75, 92, 92, 0 } }, { 11, D11 }, { 12, D11 }, { 13, D11 },
            { 14, new[] { 432, 90, 94, 0, 0, 0, 0 } }, { 15, D13 }, { 16, D13 }, { 17, D13 }, { 18, D14 }, { 19, D14 },
            { 20, new[] { 860, 1614, 67, 10, 0, 0, 1 } }, { 21, D15 }, { 22, D15 },
        };
        public const int MiddleDirtPercent = 65;

        /// <summary>Zones that a player did not need to finish the level, by case. Same as NOT_NEEDED_TO_FINISH in the world.</summary>
        public static readonly Dictionary<int, Zone> NotNeededToFinish = new Dictionary<int, Zone> { { 3, Zone.Belly }, { 6, Zone.Head } };

        /// <summary>Zones with a clean check, but with no dirt that the player can see. The mod gives the check when the sponge rubs them.</summary>
        public static readonly Dictionary<int, Zone> RubToClean = new Dictionary<int, Zone> { { 6, Zone.Head | Zone.BackLeft | Zone.BackRight } };

        public static LevelCase CaseById(int id) { return Cases.FirstOrDefault(c => c.Id == id); }

        public static bool HasPose(int dragon, int pose)
        {
            return !(dragon == Dragons.Conrad && pose == Pose.HeadLowered) && !(dragon == Dragons.Alexander && pose == Pose.Rolled);
        }
    }

    public enum Goal { NumberLevels = 0, AnyRomance = 1, SpecificRomance = 2, AllRomances = 3 }

    /// <summary>One romance ending. The order of the list is the order of the specific_route option.</summary>
    public sealed class Ending
    {
        public string Key, Scene;
        public int CaseId;
        public static readonly Ending[] All =
        {
            new Ending { Key = "ryan", Scene = "SexScene1", CaseId = 15 },
            new Ending { Key = "conrad", Scene = "SexScene3", CaseId = 19 },
            new Ending { Key = "ryan_conrad", Scene = "SexSceneRyanConrad", CaseId = 13 },
            new Ending { Key = "alexander", Scene = "SexScene2", CaseId = 22 },
        };
        public static int IndexOfCase(int caseId) { return Array.FindIndex(All, e => e.CaseId == caseId); }
    }
}
