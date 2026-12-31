// Tests without the game.
//   CoreTests.exe logic <cases.json> <lang folder>       compares the rules with the APWorld (file made by compare_logic.py)
//   CoreTests.exe server <host> <name> <lang folder>     plays against a real Archipelago server
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using DnWArchipelago.Core;
using Newtonsoft.Json.Linq;

public static class CoreTests
{
    private static int _bad;
    private static void Ok(bool ok, string what) { Console.WriteLine((ok ? "ok    " : "FAIL  ") + what); if (!ok) _bad++; }

    public static int Main(string[] a)
    {
        if (a[0] == "mesh") MeshTest(); else if (a[0] == "logic") LogicTest(a[1], a[2]); else ServerTest(a[1], a[2], a[3]);
        Console.WriteLine(_bad == 0 ? "ALL OK" : _bad + " FAILED");
        return _bad == 0 ? 0 : 1;
    }

    // A plate of skin with a bump, with and without an opening under a separate piece. After the cap, only the border of the plate is open.
    private static void MeshTest()
    {
        const int size = 21;
        foreach (string kind in new[] { "bump", "bump with seams", "separate piece over an opening" })
        {
            bool open = kind[0] == 's', seams = kind.EndsWith("seams");
            var p = new List<double>(); var part = new List<double>(); var tris = new List<int>();
            Func<int, int, double> far = (x, y) => Math.Sqrt((x - 10) * (x - 10) + (y - 10) * (y - 10));
            Func<int, int, bool, int> add = (x, y, bump) =>
            {
                double r = far(x, y);
                p.AddRange(new[] { x * 0.1, y * 0.1, !bump ? 0 : Math.Max(0, 5 - r) * 0.2 + (open ? 0.05 : 0) });
                part.Add(!bump ? 0 : open ? 1 : r < 3 ? 1 : r < 5 ? 0.2 : 0);
                return p.Count / 3 - 1;
            };
            Action<bool, Func<int, int, bool>> sheet = (bump, use) =>
            {
                var known = new Dictionary<int, int>();
                Func<int, int, int> at = (x, y) => { int v; if (seams) return add(x, y, bump); if (!known.TryGetValue(x * size + y, out v)) known[x * size + y] = v = add(x, y, bump); return v; };
                for (int x = 0; x < size - 1; x++) for (int y = 0; y < size - 1; y++)
                    if (use(x, y)) tris.AddRange(new[] { at(x, y), at(x + 1, y), at(x + 1, y + 1), at(x, y), at(x + 1, y + 1), at(x, y + 1) });
            };
            if (open) { sheet(false, (x, y) => Math.Abs(x - 9.5) > 2 || Math.Abs(y - 9.5) > 2); sheet(true, (x, y) => Math.Abs(x - 9.5) < 4 && Math.Abs(y - 9.5) < 4); }
            else sheet(true, (x, y) => true);

            var cap = new MeshCap(p.ToArray(), new[] { tris.ToArray() }, part.ToArray(), 0.3);
            int[] all = tris.Concat(cap.NewTriangles[0]).ToArray();
            double top = Enumerable.Range(0, part.Count).Where(i => cap.Removed[i]).Max(i => cap.Points[3 * i + 2]);
            Func<int, string> place = i => Math.Round(cap.Points[3 * i], 5) + " " + Math.Round(cap.Points[3 * i + 1], 5) + " " + Math.Round(cap.Points[3 * i + 2], 5);
            var edges = new Dictionary<string, int>();
            int down = 0;
            for (int k = 0; k < all.Length; k += 3)
            {
                double[][] q = Enumerable.Range(0, 3).Select(e => new[] { cap.Points[3 * all[k + e]], cap.Points[3 * all[k + e] + 1] }).ToArray();
                double area = (q[1][0] - q[0][0]) * (q[2][1] - q[0][1]) - (q[2][0] - q[0][0]) * (q[1][1] - q[0][1]);
                if (area < -1e-9) down++;
                if (new[] { place(all[k]), place(all[k + 1]), place(all[k + 2]) }.Distinct().Count() < 3) continue;
                for (int e = 0; e < 3; e++)
                {
                    string a = place(all[k + e]), b = place(all[k + (e + 1) % 3]), key = string.CompareOrdinal(a, b) < 0 ? a + "/" + b : b + "/" + a;
                    int n; edges.TryGetValue(key, out n); edges[key] = n + 1;
                }
            }
            int border = edges.Count(e => e.Value == 1);
            Ok(border == 4 * (size - 1) && down == 0 && top < 0.7 && (open ? cap.Openings == 1 && cap.Islands == 1 : cap.Caps == 1),
                "mesh, " + kind + ": caps " + cap.Caps + ", pieces " + cap.Islands + ", openings " + cap.Openings + ", border " + border + ", turned " + down + ", top " + top.ToString("0.00"));
        }
    }

    private static void LogicTest(string file, string lang)
    {
        Lang.Init(lang);
        JObject root = JObject.Parse(File.ReadAllText(file));
        int names = 0, compared = 0, wrong = 0;
        foreach (var n in (JObject)root["names"]) { names++; if (Lang.LocationName((long)n.Value) != n.Key) { if (wrong++ < 5) Console.WriteLine("  name " + n.Key + " / " + Lang.LocationName((long)n.Value)); } }
        Ok(wrong == 0, names + " check names are the same");
        wrong = 0;
        foreach (JObject world in (JArray)root["worlds"])
        {
            var data = ((JObject)world["slot_data"]).Properties().ToDictionary(p => p.Name, p => ((JValue)p.Value).Value);
            SlotOptions options = SlotOptions.Parse(data);
            long[] all = world["locations"].Select(x => (long)x).ToArray();
            foreach (JObject state in (JArray)world["states"])
            {
                var items = ((JObject)state["items"]).Properties().ToDictionary(p => long.Parse(p.Name), p => (int)p.Value);
                var logic = new Logic(options, id => { int c; return items.TryGetValue(id, out c) ? c : 0; });
                var reach = new HashSet<long>(state["reachable"].Select(x => (long)x));
                foreach (long id in all)
                {
                    compared++;
                    if (logic.CanReach(id) != reach.Contains(id) && wrong++ < 10) Console.WriteLine("  " + Lang.LocationName(id) + ": world " + reach.Contains(id));
                }
                foreach (var c in logic.Cases.Where(c => logic.IsOpen(c)))
                    foreach (long id in all.Where(i => logic.BelongsTo(c, i)))
                        if (logic.CanDoIn(c, id) && !reach.Contains(id) && wrong++ < 10) Console.WriteLine("  in " + c.Name + ": " + Lang.LocationName(id) + " is not in logic");
                // Every reachable check is possible in an open level.
                foreach (long id in reach)
                    if (!logic.Cases.Any(c => logic.IsOpen(c) && logic.BelongsTo(c, id) && logic.CanDoIn(c, id)) && wrong++ < 10) Console.WriteLine("  no level for " + Lang.LocationName(id));
            }
        }
        Ok(wrong == 0, compared + " rules are the same");
    }

    private static bool Wait(ApConnection ap, Func<bool> done, int seconds = 15)
    {
        DateTime end = DateTime.UtcNow.AddSeconds(seconds);
        while (DateTime.UtcNow < end) { ap.Pump(); if (done()) return true; Thread.Sleep(20); }
        return false;
    }

    private static void ServerTest(string host, string name, string lang)
    {
        Lang.Init(lang); Lang.Use("fr-FR");
        string folder = Path.Combine(Path.GetTempPath(), "dnwap-test-" + Guid.NewGuid());
        var lines = new List<LogLine>();
        Func<ApConnection> create = () => { var c = new ApConnection(folder); c.Message += lines.Add; c.Diagnostic += d => Console.WriteLine("  [" + d + "]"); return c; };

        var bad = create();
        bad.Connect(host, "NoSuchPlayer", "");
        Ok(Wait(bad, () => bad.Error != null) && bad.State == LinkState.Offline, "wrong name is refused: " + bad.Error);

        var ap = create();
        int refills = 0, items = 0;
        ap.RunStarted += r => r.ItemReceived += (id, use) => { items++; if (use && id == Item.BucketRefill) refills++; };
        ap.Connect(host, name, "");
        Ok(Wait(ap, () => ap.Run != null && ap.Run.ReceivedCount > 0), "connected, seed " + (ap.Run != null ? ap.Run.Save.Seed : "?") + ", error " + ap.Error);
        Run run = ap.Run;
        LevelCase first = GameData.Cases[run.Options.StartingDragon];
        Console.WriteLine("  " + run.All.Count + " checks, level 1: " + run.MissingIn(first).Count() + " left, " + run.PossibleIn(first) + " possible, " + items + " items");
        Ok(run.Logic.IsOpen(first), first.Name + " is open");
        var missing = new List<long>(); run.Logic.IsOpen(GameData.CaseById(11), missing);
        Console.WriteLine("  Conrad 4 (Ryan) needs: " + string.Join(", ", missing.Select(m => Lang.ItemName(m)).ToArray()));

        int before = run.MissingIn(first).Count(), got = run.ReceivedCount;
        run.Check(Loc.Case(first, Loc.Started), Loc.Case(first, Loc.Intro));
        Ok(run.MissingIn(first).Count() == before - 2, "2 checks done, " + (before - 2) + " left");
        Ok(Wait(ap, () => lines.Any(l => l.Mine)), "the log shows our item: " + lines.Where(l => l.Mine).Select(l => l.Rich).FirstOrDefault());
        Console.WriteLine("  received " + (run.ReceivedCount - got) + " item(s)");

        ap.Say("Bonjour <b>");
        Ok(Wait(ap, () => lines.Any(l => l.Plain.Contains("Bonjour"))), "chat: " + lines.Where(l => l.Plain.Contains("Bonjour")).Select(l => l.Rich).FirstOrDefault());

        run.CompleteLevel(first);
        Ok(run.LevelsCompleted == 1 && !run.IsGoalDone, "level 1 completed, goal " + run.GoalProgress + " / " + run.GoalTotal);
        { long[] two = { Loc.Case(GameData.CaseById(15), Loc.Completed), Loc.Case(GameData.CaseById(17), Loc.Completed) }; foreach (long id in two) run.Save.Checked.Add(id); Ok(run.LevelsCompleted == 3, "two versions of Ryan 5 count as two levels"); foreach (long id in two) run.Save.Checked.Remove(id); }
        Wait(ap, () => false, 2);
        int refillsBefore = refills, count = run.ReceivedCount;
        ap.Disconnect();

        // Second start: the same save, no refill used twice.
        refills = 0;
        ap.Connect(host, name, "");
        Ok(Wait(ap, () => ap.Run != null && ap.Run.ReceivedCount >= count), "connected again, " + count + " items");
        Wait(ap, () => false, 1);
        Ok(refills == 0, "refills are not used twice (" + refillsBefore + " the first time)");
        Ok(ap.Run.IsCompleted(first), "level 1 is still completed");
        // The server stops: checks wait, then go out after the reconnection.
        Console.WriteLine("STOP SERVER");
        if (Wait(ap, () => ap.State == LinkState.Waiting, 20))
        {
            ap.Run.Check(Loc.Music);
            Console.WriteLine("START SERVER");
            Ok(Wait(ap, () => ap.State == LinkState.Online, 60), "connected again after the server came back");
            Ok(Wait(ap, () => lines.Any(l => l.Plain.Contains("Musique changée") || l.Plain.Contains("Music Changed")), 10), "the waiting check was sent");
        }
        else Ok(false, "the stop of the server was not seen");

        foreach (LevelCase c in GameData.Cases) if (!ap.Run.IsGoalDone && ap.Run.All.Contains(Loc.Case(c, Loc.Completed))) ap.Run.CompleteLevel(c);
        Ok(ap.Run.IsGoalDone && Wait(ap, () => lines.Any(l => l.Plain.Contains("completed their goal"))), "goal sent: " + lines.Where(l => l.Plain.Contains("goal")).Select(l => l.Plain).FirstOrDefault());
        ap.Disconnect();
        Directory.Delete(folder, true);
    }
}
