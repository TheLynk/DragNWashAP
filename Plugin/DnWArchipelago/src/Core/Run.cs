using System;
using System.Collections.Generic;
using System.Linq;

namespace DnWArchipelago.Core
{
    /// <summary>The state of one Archipelago run: options, items, checks and goal. Main thread only.</summary>
    public sealed class Run
    {
        public readonly SlotOptions Options;
        public readonly Logic Logic;
        public readonly RunSave Save;
        public readonly HashSet<long> All;
        private readonly Dictionary<long, int> _items = new Dictionary<long, int>();
        private int _received;

        /// <summary>An item arrived. The bool is true for a refill or a trap that was not used yet.</summary>
        public event Action<long, bool> ItemReceived;
        /// <summary>New checks to send to the server.</summary>
        public event Action<long[]> ChecksMade;
        public event Action GoalReached;

        public Run(SlotOptions options, RunSave save, IEnumerable<long> allLocations, IEnumerable<long> checkedLocations)
        {
            Options = options;
            Save = save;
            All = new HashSet<long>(allLocations);
            Logic = new Logic(options, id => { int n; return _items.TryGetValue(id, out n) ? n : 0; });
            AddChecked(checkedLocations);
        }

        // ------------------------------------------------------------ items

        public int ReceivedCount { get { return _received; } }

        /// <summary>The full list of the server, in order. Only the new part is used.</summary>
        public void UpdateItems(IList<long> all)
        {
            for (; _received < all.Count; _received++)
            {
                long id = all[_received];
                bool fresh = _received >= Save.ProcessedItems;
                if (fresh) { Save.ProcessedItems = _received + 1; Save.Dirty = true; }
                int n; _items.TryGetValue(id, out n); _items[id] = n + 1;
                if (ItemReceived != null) ItemReceived(id, fresh && Item.IsConsumable(id));
            }
        }

        // ------------------------------------------------------------ checks

        public bool IsDone(long location) { return Save.Checked.Contains(location); }

        public void AddChecked(IEnumerable<long> locations)
        {
            foreach (long id in locations) if (Save.Checked.Add(id)) Save.Dirty = true;
        }

        /// <summary>Checks that the server added, for example the collect of another player. These levels count for the goal (section 4).</summary>
        public void ServerChecked(IEnumerable<long> locations)
        {
            int before = Save.Checked.Count;
            AddChecked(locations);
            if (Save.Checked.Count > before) CheckGoal();
        }

        /// <summary>Makes checks. IDs that are not in this run, or already done, are ignored.</summary>
        public bool Check(params long[] locations)
        {
            long[] fresh = locations.Distinct().Where(id => All.Contains(id) && !Save.Checked.Contains(id)).ToArray();
            if (fresh.Length == 0) return false;
            AddChecked(fresh);
            if (ChecksMade != null) ChecksMade(fresh);
            return true;
        }

        /// <summary>Check with a censored and an uncensored name. Only one of them is in the run.</summary>
        public bool CheckAdult(long censored) { return Check(censored, censored + 1); }

        /// <summary>Clean checks of a zone up to this percentage. zoneId 0 = the whole dragon.</summary>
        public void CheckClean(LevelCase c, int zoneId, int percent)
        {
            percent = Math.Min(100, percent);
            var ids = new List<long>();
            for (int p = 1; p <= percent; p++) ids.Add(Loc.Clean(c, zoneId, p));
            if (ids.Count > 0) Check(ids.ToArray());
        }

        /// <summary>The dragon left clean: completed, the dialogues, and the clean checks of the zones that the player owns.</summary>
        public void CompleteLevel(LevelCase c)
        {
            Check(Loc.Case(c, Loc.Completed), Loc.Case(c, Loc.Intro), Loc.Case(c, Loc.SimpleDialogue), Loc.Case(c, Loc.Middle), Loc.Case(c, Loc.Ending));
            if (c.HasWash)
            {
                CheckClean(c, 0, 100);
                foreach (var z in GameData.ZoneIds) if ((c.Zones & z.Key) != 0 && Logic.HasZone(z.Key, c.Dragon)) CheckClean(c, z.Value, 100);
                if ((c.Zones & Zone.Paws) != 0 && GameData.SinglePaws.All(p => (c.Zones & p) == 0 || Logic.HasZone(p, c.Dragon))) CheckClean(c, GameData.GroupedPawsId, 100);
            }
            CheckGoal();
        }

        public int CratesOpened { get { return IsDone(Loc.Crates + 1) ? 2 : IsDone(Loc.Crates) ? 1 : 0; } }

        // ------------------------------------------------------------ counters

        public IEnumerable<long> ChecksOf(LevelCase c) { return All.Where(id => Logic.BelongsTo(c, id)); }
        public IEnumerable<long> MissingIn(LevelCase c) { return ChecksOf(c).Where(id => !IsDone(id)); }
        public int PossibleIn(LevelCase c) { return MissingIn(c).Count(id => Logic.CanDoIn(c, id)); }

        // ------------------------------------------------------------ goal

        public bool SeeEnding(string key)
        {
            if (!Save.Endings.Add(key)) return false;
            Save.Dirty = true;
            CheckGoal();
            return true;
        }

        public bool IsCompleted(LevelCase c) { return IsDone(Loc.Case(c, Loc.Completed)); }

        /// <summary>Levels completed. Each route version of a level counts.</summary>
        public int LevelsCompleted { get { return GameData.Cases.Count(IsCompleted); } }

        public int GoalProgress
        {
            get
            {
                switch (Options.Goal)
                {
                    case Goal.NumberLevels: return LevelsCompleted;
                    case Goal.SpecificRomance: return Save.Endings.Contains(Ending.All[Options.SpecificRoute].Key) ? 1 : 0;
                    default: return Save.Endings.Count;
                }
            }
        }

        public int GoalTotal { get { return Options.Goal == Goal.NumberLevels ? Options.LevelsRequired : Options.Goal == Goal.AllRomances ? Ending.All.Length : 1; } }
        public bool IsGoalDone { get { return GoalProgress >= GoalTotal; } }

        public void CheckGoal() { if (IsGoalDone && GoalReached != null) GoalReached(); }
    }
}
