// TEMPORARY tool: measures the dirt of all levels and writes dirt-data.txt. It makes no check and changes nothing in the run.
// To remove it: delete Measure.cs and MeasureBody.cs, then the lines that end with "// Measure".
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using DnWArchipelago.Core;
using UnityEngine;

namespace DnWArchipelago.Game
{
    internal sealed partial class Client
    {
        private static readonly string[] BodyNames = { "RYAN", "CONRAD", "ALEXANDER" };
        private List<LevelCase> _tour;          // not null while the tour runs
        private int _tourAt, _tourTotal, _tourGood;
        private float _tourNext, _tourSince;
        private Body _tourBody;
        private string _washText = "";
        private float _washNext;
        private int _washCase;

        private bool Touring { get { return _tour != null; } }
        private static bool French { get { return Lang.Code == "fr"; } }
        private static string N(float v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }

        private void Data(string text)
        {
            try { File.AppendAllText(Path.Combine(_folder, "dirt-data.txt"), text + Environment.NewLine); }
            catch (Exception e) { if (Rate("dirt-data", 60f)) Log("dirt-data.txt: " + e.Message); }
        }

        private void DataHeader(string title)
        {
            Data("");
            Data("=== " + title + ", " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + ", mod " + ArchipelagoMod.Version + ", limits of the game: allCleanThreshold "
                + G.GetStatic("LevelEvaluator", "allCleanThreshold") + ", lazyCleaned " + G.GetStatic("LevelEvaluator", "lazyCleaned"));
        }

        // ------------------------------------------------------------ tour of all levels

        private void DrawTourButton(Rect r)
        {
            if (_phase == Phase.None && GUI.Button(r, French ? "Mesurer la saleté (temporaire)" : "Measure the dirt (temporary)", _button)) _tourStart = true;
        }
        private bool _tourStart;

        private void DrawTour()
        {
            Fill(new Rect(0, 0, _w, H), new Color(0.05f, 0.07f, 0.1f, 1f));
            LevelCase c = _tour[Mathf.Min(_tourAt, _tour.Count - 1)];
            GUI.Label(new Rect(0, H / 2 - 120, _w, 60), (French ? "Mesure de la saleté : " : "Measuring the dirt: ") + (_tourAt + 1) + " / " + _tour.Count, _toastStyle);
            GUI.Label(new Rect(0, H / 2 - 50, _w, 60), Lang.CaseName(c), _toastStyle);
            GUI.Label(new Rect(0, H / 2 + 30, _w, 60), (French ? "Aucun check ne part. Touche pour arrêter : " : "No check is sent. Key to stop: ") + _menuKey.Value.ToUpperInvariant(), _toastStyle);
        }

        private void UpdateTour()
        {
            if (_tourStart)
            {
                _tourStart = false;
                if (!Active || _phase != Phase.None) return;
                _tour = GameData.Cases.Where(c => c.HasWash).ToList();
                _tourAt = -1; _tourGood = 0;
                DataHeader("Dirt at the start of each level");
                NextTourLevel();
                return;
            }
            if (!Touring) return;
            if (!Active || G.KeyPressed(_menuKey.Value)) { EndTour(true); return; }
            if (_phase == Phase.None) { TourFailed("the level did not start"); return; }
            if (Time.unscaledTime - _tourSince > 60f) { TourFailed("no answer in 60 seconds"); return; }
            if (_phase != Phase.Measuring || Time.unscaledTime < _tourNext) return;
            _tourNext = Time.unscaledTime + 0.5f;
            var skin = G.Get(G.Dragon, "skin") as SkinnedMeshRenderer;
            // The names of the bodies: DERG_BOD (Ryan), CONRAD_BOD, ALEXANDER_BOD.
            string name = skin != null ? skin.name.ToUpperInvariant().Replace("DERG_BOD", "RYAN") : "";
            if (!name.StartsWith(BodyNames[_case.Dragon], StringComparison.Ordinal)) return;
            if (_tourBody == null || _tourBody.Skin != skin) { DropTourBody(); _tourBody = new Body(skin); _tourTotal = 0; return; }
            try
            {
                if (!_tourBody.Measure()) { TourFailed("the dirt cannot be read"); return; }
                int total = _tourBody.Dirty.Sum();
                if (total == 0 || total != _tourTotal) { _tourTotal = total; return; }   // two equal values: the level is ready
                Data("");
                Data("[" + _case.Id + "] " + _case.Name + ", level " + _case.Level + ", total " + total + ", " + skin.name);
                Data("zones: " + ZoneCounts(_tourBody));
                foreach (string line in _tourBody.DirtReport()) Data(line);
                _tourGood++;
                NextTourLevel();
            }
            catch (Exception e) { Log("ERROR measure: " + e); TourFailed(e.GetType().Name + " " + e.Message); }
        }

        private void TourFailed(string why)
        {
            Data("");
            Data("[" + _tour[_tourAt].Id + "] " + _tour[_tourAt].Name + ": FAILED, " + why + ", phase " + _phase + ", level index " + G.LevelIndex);
            NextTourLevel();
        }

        private void NextTourLevel()
        {
            DropTourBody();
            _tourAt++;
            _tourSince = Time.unscaledTime;
            if (_tourAt >= _tour.Count) { EndTour(false); return; }
            Launch(_tour[_tourAt]);
        }

        private void EndTour(bool stopped)
        {
            Data((stopped ? "=== Stopped, " : "=== End, ") + _tourGood + " / " + _tour.Count + " levels measured");
            DropTourBody();
            _tour = null;
            Toast((French ? "Mesure finie. Fichier : " : "Measure finished. File: ") + "dirt-data.txt", 10f);
            if (_phase == Phase.None) { _windowOpen = Active; return; }
            LeaveLevel();
            SetPhase(Phase.Leaving);
            BackToMenu(0f);
        }

        private void DropTourBody() { if (_tourBody != null) _tourBody.Destroy(); _tourBody = null; _tourTotal = 0; }

        private static string ZoneCounts(Body body)
        {
            return string.Join(", ", Enumerable.Range(0, body.Dirty.Length).Where(i => body.Dirty[i] > 0).Select(i => (BodyZone)i + " " + body.Dirty[i]).ToArray());
        }

        // ------------------------------------------------------------ data while the player washes

        /// <summary>One line each time the bar or a zone changes, at most one per second.</summary>
        private void MeasureWash(float bar)
        {
            string talk = G.Float(G.Get(Bars, "talkBar"), "_progressTarget") >= 0.5f ? ", wants to talk" : "";
            string soap = N(G.Float(G.Get(Bars, "soapBar"), "_progressTarget") * 100f);
            string zones = string.Join(", ", Enumerable.Range(0, _body.Dirty.Length).Where(i => _body.Dirty[i] > 0).Select(i => (BodyZone)i + " " + _body.Cleaned[i] + "/" + _body.Dirty[i]).ToArray());
            string text = "bar " + N(bar * 100f) + ", soapy " + soap + talk + ", " + zones;
            if (text == _washText || Time.unscaledTime < _washNext) return;
            if (_washText.Length == 0 || _washCase != _case.Id)
            {
                _washCase = _case.Id;
                string locked = string.Join(", ", GameData.ZoneIds.Keys.Where(z => (_case.NeededZones & z) != 0 && !Logic.HasZone(z, _case.Dragon)).Select(z => z.ToString()).ToArray());
                DataHeader("Wash of [" + _case.Id + "] " + _case.Name + ", locked zones: " + (locked.Length > 0 ? locked : "none"));
            }
            _washText = text; _washNext = Time.unscaledTime + 1f;
            Data(DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "  " + text);
        }
    }

    /// <summary>A group of dirty points that touch each other.</summary>
    internal sealed class Spot
    {
        public readonly List<int> Points = new List<int>();

        /// <summary>The spots of a square image, the largest first. A point is dirty when value[i] is above the limit.</summary>
        public static List<Spot> Find(byte[] value, int size, int limit)
        {
            var spots = new List<Spot>();
            var seen = new bool[value.Length];
            var next = new Stack<int>();
            for (int i = 0; i < value.Length; i++)
            {
                if (seen[i] || value[i] <= limit) continue;
                var spot = new Spot();
                seen[i] = true; next.Push(i);
                while (next.Count > 0)
                {
                    int p = next.Pop(), px = p % size, py = p / size;
                    spot.Points.Add(p);
                    for (int y = Math.Max(0, py - 1); y <= Math.Min(size - 1, py + 1); y++)
                        for (int x = Math.Max(0, px - 1); x <= Math.Min(size - 1, px + 1); x++)
                        {
                            int q = y * size + x;
                            if (!seen[q] && value[q] > limit) { seen[q] = true; next.Push(q); }
                        }
                }
                spots.Add(spot);
            }
            return spots.OrderByDescending(s => s.Points.Count).ToList();
        }
    }
}
