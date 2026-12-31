// What the player does in the level: this file finds it in the game, and makes the checks.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using DnWArchipelago.Core;
using UnityEngine;

namespace DnWArchipelago.Game
{
    using Pose = Core.Pose;

    internal sealed partial class Client
    {
        private Body _body;
        private string _dragonState = "";
        private float _nextMeasure, _nextTasks, _tasksAt, _debrisStart, _taskBefore = -1f;
        private bool _tasksReady, _measureFailed, _splashHooked;
        private int _tasksDone = -1, _taskWanted = -1, _thrown, _thrownUsed;
        private bool _litterHeld;
        private float _taskAt;
        private object _runner;
        private readonly List<string> _nodes = new List<string>();
        private string _node = "";
        private Component _hand;
        private double _lastTouch = -1;
        private readonly Dictionary<Component, float> _buttons = new Dictionary<Component, float>();
        private readonly Component[] _sparks = new Component[3];    // VisualEffect (VFX Graph), not ParticleSystem
        private readonly bool[] _sparksOn = new bool[3];
        private readonly HashSet<string> _barksSeen = new HashSet<string>(), _barksLogged = new HashSet<string>();
        private readonly Dictionary<string, bool> _flagsSeen = new Dictionary<string, bool>();
        private string _zoneText = "";
        private readonly Dictionary<Zone, int> _rubs = new Dictionary<Zone, int>();
        private float _nextRub;

        private void StartSignals()
        {
            _dragonState = ""; _tasksReady = false; _debrisStart = 0f; _taskBefore = -1f; _tasksDone = -1; _taskWanted = -1; _thrown = 0; _thrownUsed = 0; _litterHeld = false; _runner = null; _nodes.Clear(); _node = ""; _hand = null; _lastTouch = -1;
            _barksSeen.Clear(); _flagsSeen.Clear(); _hiddenCase = 0; _hiddenSince = 0f; _zoneText = ""; _measureFailed = false; Logic.FullBarCase = 0; Logic.TalkCase = 0; _bars = null; _washText = ""; _lastBar = _loggedBar = 0f; _rubs.Clear(); _edgeRubs.Clear(); _edgeCleaned.Clear();
            _buttons.Clear();
            foreach (Component b in G.InScene("InteractableJukebox").Concat(G.InScene("InteractableDismissButton"))) _buttons[b] = G.Float(b, "lastInteractTime");
            Component[] all = G.InScene("UnityEngine.VFX.VisualEffect").ToArray();
            for (int i = 0; i < 3; i++)
            {
                string end = "light_spark_" + (i + 1) + "/sparks";
                _sparks[i] = all.FirstOrDefault(p => G.PathOf(p.transform).EndsWith(end, StringComparison.Ordinal));
                _sparksOn[i] = true;    // an effect that already plays does not count
                if (_sparks[i] == null) Log("Outlet effect not found: " + end + " (" + all.Length + " visual effects)");
            }
            HookSplash();
        }

        private void UpdateSignals()
        {
            Safe("state", ReadState);
            if (_phase != Phase.Playing) return;
            Safe("body", ReadBody);
            Safe("dialogue", ReadDialogue);
            Safe("barks", ReadBarks);
            Safe("touch", ReadTouch);
            Safe("buttons", ReadButtons);
            Safe("outlets", ReadOutlets);
            Safe("litter", WatchLitter);
            Safe("tasks", ReadTasks);
        }

        // One broken signal must not stop the others.
        private void Safe(string name, Action a)
        {
            try { a(); }
            catch (Exception e) { if (Rate("error-" + name, 60f)) Log("ERROR " + name + ": " + e); }
        }

        private void ReadState()
        {
            string state = G.DragonState;
            if (state == _dragonState || state.Length == 0) return;
            Log("Dragon state: " + state);
            _dragonState = state;
            if (state == "WalkingToExit") LevelCompleted();
        }

        private bool Washing { get { return _dragonState == "WaitingOnBeingWashed" || _dragonState == "WaitingOnExitButton"; } }

        // ------------------------------------------------------------ cleaning

        private bool _torsoLogged;

        private void CloseSkin()
        {
            if (Run.Options.Adult || _case.Dragon != Dragons.Conrad) return;
            try { Log("Skin closed: " + _body.CloseSkin()); } catch (Exception e) { Log("ERROR skin: " + e); }
        }

        private void ReadBody()
        {
            var skin = G.Get(G.Dragon, "skin") as SkinnedMeshRenderer;
            if (_body != null && _body.Skin != skin) { _body.Destroy(); _body = null; _boneScales.Clear(); }
            if (skin == null) return;
            if (_body == null) { _body = new Body(skin); _torsoLogged = false; Log("Dragon body: " + skin.name + ", " + skin.bones.Length + " bones"); CloseSkin(); }
            if (!_case.HasWash || !Washing || _measureFailed || Time.unscaledTime < _nextMeasure) return;
            _nextMeasure = Time.unscaledTime + 0.5f;

            float bar = ReadBar();
            if (bar > 0f) Run.CheckClean(_case, 0, Mathf.FloorToInt(bar * 100f + 0.01f));
            ReadTalkBar();
            if (!_body.Measure()) { _measureFailed = true; Log("ERROR: the dirt of the zones cannot be read"); return; }

            MeasureWash(bar); // Measure

            var dirty = new Dictionary<Zone, int>();
            var cleaned = new Dictionary<Zone, int>();
            for (int i = 0; i < _body.Dirty.Length; i++)
            {
                // Adult content off: the player does not see this dirt. The other dirt of the belly decides alone.
                if (!Run.Options.Adult && (BodyZone)i == BodyZone.Intimate && _body.Dirty[(int)BodyZone.Body] > 0) continue;
                Zone z = Body.ToZone((BodyZone)i);
                int d, c; dirty.TryGetValue(z, out d); cleaned.TryGetValue(z, out c);
                dirty[z] = d + _body.Dirty[i]; cleaned[z] = c + _body.Cleaned[i];
            }
            if (!_torsoLogged && _case.Dragon == Dragons.Conrad)
            {
                // Needed to know if the torso can move from the tail to the belly for the wash too.
                _torsoLogged = true;
                Log("Conrad: dirt of the torso " + _body.Dirty[(int)BodyZone.Torso] + ", of the tail alone " + _body.Dirty[(int)BodyZone.Tail] + ", of the belly " + _body.Dirty[(int)BodyZone.Body] + " + " + _body.Dirty[(int)BodyZone.Intimate]);
                foreach (Transform b in _body.Skin.bones)
                    if (b != null && (b.name == "root.x" || b.name.StartsWith("c_spline") || b.name == "c_subneck_1.x" || b.name == "c_tail_00.x" || b.name == "c_tail_03.x")) Log("Bone " + b.name + ": " + b.position);
            }
            var text = new List<string>();
            foreach (var id in GameData.ZoneIds)
            {
                if ((_case.Zones & id.Key) == 0) continue;
                int p = IsRubbed(id.Key) || IsStuck(id.Key, dirty[id.Key], cleaned[id.Key]) ? 100 : ZonePercent(dirty[id.Key], cleaned[id.Key], bar);
                text.Add(id.Key + " " + p + "% of " + dirty[id.Key]);
                if (p > 0 && Logic.HasZone(id.Key, _case.Dragon)) Run.CheckClean(_case, id.Value, p);
            }
            Zone[] paws = GameData.SinglePaws.Where(z => (_case.Zones & z) != 0).ToArray();
            if (paws.Length > 0 && paws.All(z => Logic.HasZone(z, _case.Dragon)))
            {
                int p = paws.All(IsRubbed) ? 100 : ZonePercent(paws.Sum(z => dirty[z]), paws.Sum(z => cleaned[z]), bar);
                if (p > 0) Run.CheckClean(_case, GameData.GroupedPawsId, p);
            }
            string all = string.Join(", ", text.ToArray());
            HelpHiddenDirt(bar, dirty, cleaned, all);
            if (bar >= 0.999f && Logic.FullBarCase != _case.Id)
            {
                // The zones here show how much dirt the game removes itself. Needed to correct the rules.
                Logic.FullBarCase = _case.Id;
                string locked = string.Join(", ", GameData.ZoneIds.Keys.Where(z => (_case.NeededZones & z) != 0 && !Logic.HasZone(z, _case.Dragon)).Select(z => z.ToString()).ToArray());
                Log("Bar full: " + (_lastBar * 100f).ToString("0.0") + "% just before, locked zones [" + locked + "], limits of the game " + G.GetStatic("LevelEvaluator", "allCleanThreshold") + " / " + G.GetStatic("LevelEvaluator", "lazyCleaned") + ", last read [" + _zoneText + "], now " + all);
            }
            if (bar < 0.999f) _lastBar = bar;
            if ((all != _zoneText || Mathf.Abs(bar - _loggedBar) >= 0.01f) && Rate("zones", 10f)) { _zoneText = all; _loggedBar = bar; Log("Clean: bar " + (bar * 100f).ToString("0.0") + "%, " + all); }
        }

        // The player sees no dirt on these zones. So the check comes when the wet sponge rubs the zone for about one second.
        private float _lastBar, _loggedBar;
        private Component _bars;
        /// <summary>The bars at the top of the screen, or null.</summary>
        private Component Bars
        {
            get
            {
                if (_bars == null && Rate("bars", 0.5f)) _bars = G.InScene("UiProgressBars").FirstOrDefault(b => b.gameObject.activeInHierarchy);
                return _bars;
            }
        }

        // The game shows "needs to talk": the middle dialogue is open, even when the rules ask for more zones.
        private void ReadTalkBar()
        {
            if (Logic.TalkCase == _case.Id) return;
            if (Bars == null || G.Float(G.Get(Bars, "talkBar"), "_progressTarget") < 0.5f) return;
            Logic.TalkCase = _case.Id;
            Log("The dragon wants to talk: " + _zoneText);
        }

        // ---- dirt on the intimate part, with adult content off

        private float _hiddenSince;
        private int _hiddenCase;

        /// <summary>The player cannot see or reach all of the hidden dirt, but the bar counts it. So a level could stay below the limit
        /// of the game. When all the other open zones are clean and the bar does not fill in ten seconds, the mod cleans the rest.</summary>
        private void HelpHiddenDirt(float bar, Dictionary<Zone, int> dirty, Dictionary<Zone, int> cleaned, string all)
        {
            Zone hidden;
            if (Run.Options.Adult || !GameData.RubToCleanCensored.TryGetValue(_case.Id, out hidden) || _hiddenCase == _case.Id) return;
            // The rules decide which zones are enough to finish. A locked zone that is not needed does not stop the help.
            bool ready = bar >= 0f && bar < 0.999f && Run.IsDone(Loc.Case(_case, Loc.Middle)) && Logic.CanDoIn(_case, Loc.Case(_case, Loc.Completed));
            foreach (Zone z in GameData.BodyParts)
            {
                if (!ready || (_case.NeededZones & z) == 0 || !Logic.HasZone(z, _case.Dragon)) continue;
                int d, c; dirty.TryGetValue(z, out d); cleaned.TryGetValue(z, out c);
                ready = (hidden & z) != 0 || d == 0 || ZonePercent(d, c, bar) >= 100;
            }
            if (!ready) { _hiddenSince = 0f; return; }
            if (_hiddenSince == 0f) { _hiddenSince = Time.unscaledTime; return; }
            if (Time.unscaledTime - _hiddenSince < 10f) return;
            _hiddenCase = _case.Id;
            Log("Hidden dirt: the mod cleans the rest, bar " + (bar * 100f).ToString("0.0") + "%, " + all);
            Component cheat = G.InScene("InstantCleanDragonCheat").FirstOrDefault();
            if (cheat != null) G.Call(cheat, "OnClicked"); else G.CallStatic(G.StateName, "SparkleClean");
        }

        private bool CanRub(Zone zone) { return (GameData.HiddenZones(_case.Id, Run.Options.Adult) & zone) != 0; }
        private bool IsRubbed(Zone zone) { int n; return CanRub(zone) && _rubs.TryGetValue(zone, out n) && n >= 10; }

        private void Rub(Zone zone)
        {
            if (!Washing || Time.unscaledTime < _nextRub || !CanRub(zone) || IsRubbed(zone)) return;
            _nextRub = Time.unscaledTime + 0.1f;
            int n;
            _rubs.TryGetValue(zone, out n);
            _rubs[zone] = n + 1;
            if (n + 1 == 10) Log("Rubbed: " + zone);
        }

        // ---- a stain that crosses the edge of a locked zone

        private readonly Dictionary<Zone, int> _edgeRubs = new Dictionary<Zone, int>(), _edgeCleaned = new Dictionary<Zone, int>();
        private float _nextEdgeRub;

        private bool SomeZoneLocked { get { return GameData.BodyParts.Any(z => (_case.NeededZones & z) != 0 && !Logic.HasZone(z, _case.Dragon)); } }

        private void RubEdge(Zone zones)
        {
            if (!Washing || Time.unscaledTime < _nextEdgeRub) return;
            _nextEdgeRub = Time.unscaledTime + 0.1f;
            foreach (Zone z in GameData.BodyParts) if ((zones & z) != 0) { int n; _edgeRubs.TryGetValue(z, out n); _edgeRubs[z] = n + 1; }
        }

        /// <summary>True when the wet sponge rubs an open zone for about four seconds and no more dirt goes away, because the rest is
        /// behind a locked zone. At least a third of the zone must be clean.</summary>
        private bool IsStuck(Zone zone, int dirty, int cleaned)
        {
            int before, n;
            if (!SomeZoneLocked || !Logic.HasZone(zone, _case.Dragon) || cleaned * 3 < dirty || cleaned == 0) return false;
            if (!_edgeCleaned.TryGetValue(zone, out before) || cleaned > before) { _edgeCleaned[zone] = cleaned; _edgeRubs[zone] = 0; return false; }
            if (!_edgeRubs.TryGetValue(zone, out n) || n < 40) return false;
            if (n < 100000) { _edgeRubs[zone] = 100000; Log("Edge of a locked zone: " + zone + " counts as clean, " + cleaned + " of " + dirty); }
            return true;
        }

        // The mod sees some dirt that the player cannot reach, so a zone is clean a little before 100 %.
        private int ZonePercent(int dirty, int cleaned, float bar)
        {
            if (dirty == 0) return 0;
            if (bar >= 0.999f || dirty - cleaned <= 2 && cleaned > 0) return 100;
            // With a locked zone next to it, the player cannot reach all of a stain that crosses the edge.
            int full = SomeZoneLocked ? Mathf.Min(_zoneFull.Value, 60) : _zoneFull.Value;
            return Mathf.Min(100, Mathf.FloorToInt(100f * cleaned / dirty * 100f / Mathf.Clamp(full, 10, 100)));
        }

        // ------------------------------------------------------------ dialogues

        private void ReadDialogue()
        {
            if (!G.Alive(_runner))
            {
                _runner = null;
                if (!Rate("runner", 1f)) return;
                _runner = G.InScene("Yarn.Unity.DialogueRunner").FirstOrDefault();
                if (_runner == null) return;
            }
            object running = G.Get(_runner, "IsDialogueRunning");
            string node = running is bool && (bool)running ? Convert.ToString(G.Get(G.Get(_runner, "Dialogue"), "CurrentNode")) : "";
            if (node == _node) return;
            _node = node;
            if (node.Length > 0) { Log("Dialogue: " + node); _nodes.Add(node); return; }
            foreach (string n in _nodes) DialogueDone(n.ToLowerInvariant());
            _nodes.Clear();
        }

        private void DialogueDone(string n)
        {
            if (n.Contains("intro")) Run.Check(Loc.Case(_case, Loc.Intro), Loc.Case(_case, Loc.SimpleDialogue));
            // Alexander 5 on the Ryan + Conrad route has its own middle dialogue, with the romance choice.
            else if (n.Contains("required") || n == "alexander_5_romance_route") Run.Check(Loc.Case(_case, Loc.Middle));
            else if (n.Contains("outro")) Run.Check(Loc.Case(_case, Loc.Ending));
            if (_case.Level == GameData.QuestionLevel && n == "alexander_questions") Run.Check(Loc.Case(_case, Loc.Questions));
            if (_case.Level != GameData.PicnicLevel) return;
            if (n == "ryan_grab_basket") Run.Check(Loc.Case(_case, Loc.Basket));
            int food = Array.IndexOf(new[] { "ryan_egg", "ryan_ham", "ryan_grapes", "ryan_melon" }, n);
            if (food >= 0) Run.Check(Loc.Case(_case, Loc.Foods + food));
        }

        // ------------------------------------------------------------ reactions of the dragon

        private void ReadBarks()
        {
            object barker = G.Get(G.Dragon, "barker");
            if (barker == null) { _barksSeen.Clear(); return; }
            var now = new HashSet<string>();
            AddBark(now, G.Get(barker, "baseMachine"));
            var flinches = G.Get(barker, "flinchMachines") as IEnumerable;
            if (flinches != null) foreach (object m in flinches) AddBark(now, m);
            // The bark of Conrad on his back does not have the name of the one of Ryan. The animations of both have "rollover" in their name.
            if (RollsOver(barker)) now.Add("rollover");
            foreach (string bark in now)
            {
                if (_barksSeen.Contains(bark)) continue;
                if (_barksLogged.Add(_case.Dragon + bark)) Log("Bark: " + bark);
                Bark(bark);
            }
            _barksSeen.Clear();
            _barksSeen.UnionWith(now);
        }

        private static void AddBark(HashSet<string> list, object machine)
        {
            object bark = G.Get(machine, "currentBark");
            if (bark == null) return;
            if (bark.GetType().Name == "DragonBarkAnimationPlayVFX" && Convert.ToString(G.Get(bark, "description")) == "rubbed!") { list.Add("heart"); return; }
            string name = Convert.ToString(G.Get(bark, "boolName"));
            if (name.Length == 0) return;
            string text = (name + " " + Convert.ToString(G.Get(bark, "description"))).ToLowerInvariant();
            list.Add(text.Contains("rollover") || text.Contains("rolling over") ? "rollover" : name);
        }

        private static bool RollsOver(object barker)
        {
            var animator = G.Get(barker, "animator") as Animator;
            if (animator == null) return false;
            foreach (AnimatorClipInfo info in animator.GetCurrentAnimatorClipInfo(0))
            {
                string clip = info.clip == null ? "" : info.clip.name.ToLowerInvariant();
                if (info.weight > 0.5f && clip.Contains("rollover") && !clip.Contains("exit")) return true;
            }
            return false;
        }

        private void Bark(string bark)
        {
            int d = _case.Dragon;
            switch (bark)
            {
                case "footraise/LeftFront": PoseDone(Pose.FrontLeft); break;
                case "footraise/RightFront": PoseDone(Pose.FrontRight); break;
                case "footraise/LeftBack": PoseDone(Pose.BackLeft); break;
                case "footraise/RightBack": PoseDone(Pose.BackRight); break;
                case "TailRaise": PoseDone(Pose.Tail); break;
                case "rollover": PoseDone(Pose.Rolled); break;
                case "Kneel": PoseDone(Pose.HeadLowered); break;
                case "SitDown": if (d == Dragons.Alexander) Run.Check(Loc.Sit, Loc.Case(_case, Loc.CaseSit)); break;
                case "Sputter": case "ShakeWater": Run.Check(Loc.Dragon(d, Loc.FaceSprayed), Loc.Case(_case, Loc.CaseFace)); break;
                case "heart": Run.Check(Loc.Dragon(d, Loc.Heart), Loc.Case(_case, Loc.CaseHeart)); break;
            }
        }

        private void PoseDone(int pose) { Run.Check(Loc.Poses + pose, Loc.Dragon(_case.Dragon, pose), Loc.Case(_case, Loc.CasePoses + pose)); }

        // ------------------------------------------------------------ hand and water

        private bool IsDragon(Collider col) { return col != null && _body != null && _body.Skin != null && col.transform.IsChildOf(_body.Skin.transform.root); }

        private static Zone TouchZone(BodyZone z) { return z == BodyZone.Torso ? Zone.Belly : Body.ToZone(z); }

        private void ReadTouch()
        {
            if (_hand == null) { if (!Rate("hand", 1f)) return; _hand = G.InScene("PlapperHand").FirstOrDefault(); _lastTouch = -1; }
            if (_hand == null) return;
            object v = G.Get(_hand, "lastPlapTime");
            double time = v is double ? (double)v : -1;
            bool touched = time != _lastTouch && _lastTouch >= 0;
            _lastTouch = time;
            if (!touched || !IsDragon(G.Get(_hand, "plapCollider") as Collider)) return;
            // The skin gives the part of the body: the belly is more than 0.5 m from any bone.
            var point = (Vector3)G.Get(_hand, "plapPosition");
            BodyZone zone = _body.ZoneAt(point);
            Transform bone = _body.NearestBone(point, 0.5f);
            BodyZone near = bone != null ? Body.ZoneOfBone(bone.name) : BodyZone.Other;
            string text = "Touch: skin " + zone + ", bone " + (bone != null ? bone.name + " (" + near + ")" : "none");
            if (Rate(text, 10f)) Log(text);
            if (near == BodyZone.Intimate) IntimateDone(Loc.IntimateTouched, bone.name);
            if (zone == BodyZone.Intimate) return;
            int part = Array.IndexOf(GameData.BodyParts, TouchZone(zone));
            if (part < 0) part = Array.IndexOf(GameData.BodyParts, TouchZone(near));
            if (part >= 0) Run.Check(Loc.Dragon(_case.Dragon, Loc.Touched + part), Loc.Case(_case, Loc.CaseTouched + part));
        }

        // Offsets: 0 = the whole area, 2 = middle, 4 = left, 6 = right.
        private void IntimateDone(int offset, string bone)
        {
            if (!Run.Options.Adult || !_case.AdultTouch) return;
            int side = Body.Side(bone);
            string n = bone.ToLowerInvariant();
            long first = Loc.Dragon(_case.Dragon, offset);
            Run.CheckAdult(first);
            if (side < 0) Run.CheckAdult(first + 4);
            else if (side > 0) Run.CheckAdult(first + 6);
            else if (!n.Contains("ball")) Run.CheckAdult(first + 2);
        }

        private void HookSplash()
        {
            if (_splashHooked) return;
            _splashHooked = true;
            try
            {
                FieldInfo field = G.Find("WalkNWashParticleSpline").GetField("splashHit", G.Any);
                ParameterExpression[] ps = field.FieldType.GetMethod("Invoke").GetParameters().Select(x => Expression.Parameter(x.ParameterType, x.Name)).ToArray();
                Expression call = Expression.Call(Expression.Constant(this), GetType().GetMethod("OnSplash", G.Any), Expression.Convert(ps[1], typeof(Collider)), Expression.Convert(ps[2], typeof(Vector3)));
                Delegate d = Expression.Lambda(field.FieldType, call, ps).Compile();
                field.SetValue(null, Delegate.Combine(field.GetValue(null) as Delegate, d));
            }
            catch (Exception e) { Log("Water hits: not available (" + G.Inner(e) + ")"); }
        }

        private void OnSplash(Collider col, Vector3 point)
        {
            try
            {
                if (!Active || _phase != Phase.Playing || !Run.Options.Adult || !IsDragon(col) || !Rate("splash", 0.1f)) return;
                if (G.Name(HeldTool) != "Sprayer") return;
                Transform bone = _body.NearestBone(point, 0.5f);
                if (bone != null && Body.ZoneOfBone(bone.name) == BodyZone.Intimate) IntimateDone(Loc.IntimateSprayed, bone.name);
            }
            catch (Exception e) { if (Rate("error-splash", 60f)) Log("ERROR splash: " + e); }
        }

        // ------------------------------------------------------------ objects

        private const string Tools = "com.gatordragongames.washnwalk.tools.";
        private static object HeldTool { get { return G.CallStatic(Tools + "ToolManager", "GetCurrentTool"); } }

        private void ReadButtons()
        {
            foreach (Component b in _buttons.Keys.ToList())
            {
                if (b == null) { _buttons.Remove(b); continue; }
                float time = G.Float(b, "lastInteractTime");
                if (time == _buttons[b]) continue;
                _buttons[b] = time;
                bool music = b.GetType().Name == "InteractableJukebox";
                if (!Logic.Has(music ? Item.Jukebox : Item.Gate)) continue;
                if (music) Run.Check(Loc.Music, Loc.Case(_case, Loc.CaseMusic)); else Run.Check(Loc.GateButton);
            }
        }

        private void ReadOutlets()
        {
            for (int i = 0; i < 3; i++)
            {
                if (_sparks[i] == null) continue;
                object count = G.Get(_sparks[i], "aliveParticleCount");
                bool on = count is int && (int)count > 0 && _sparks[i].gameObject.activeInHierarchy;
                bool started = on && !_sparksOn[i];
                _sparksOn[i] = on;
                if (!started) continue;
                string tool = G.Name(HeldTool);
                int action = tool == "Sponge" ? (SpongeFill() > 0.001f ? 2 : 1) : tool == "EmptyHands" || tool.Length == 0 ? 0 : -1;
                Log("Outlet " + (i + 1) + " with " + (tool.Length == 0 ? "no tool" : tool) + ", action " + action);
                if (action >= 0) Run.Check(Loc.Outlet(i, action), Loc.Case(_case, Loc.CaseOutlets + i * 3 + action));
            }
        }

        private static float SpongeFill()
        {
            Component sponge = G.InScene(Tools + "ToolModelSponge").FirstOrDefault(c => c.gameObject.activeInHierarchy);
            return sponge != null ? G.Float(sponge, "fillAmount") : 0f;
        }

        // ------------------------------------------------------------ sticks, bandages, boots, mount

        private void ReadTasks()
        {
            if (Time.unscaledTime < _nextTasks) return;
            _nextTasks = Time.unscaledTime + 0.25f;

            // The game sets these flags to true when it is done.
            if (Run.Options.Adult)
            {
                if (Rose("DragonFinishedFromHandJob") && _case.Finish) Run.CheckAdult(Loc.Case(_case, Loc.Finish));
                if (Rose("DragonOnaholeSexCompleted") && _case.Mount) Run.CheckAdult(Loc.Case(_case, Loc.MountUsed));
                if (_case.Level == GameData.MountLevel && MountAssembled()) Run.CheckAdult(Loc.Case(_case, Loc.MountAssembled));
            }
            if (Rose("HasPhoenixFeather")) Run.Check(Loc.StoreFeather);

            int level = _case.Level;
            if (level != GameData.StickLevel && level != GameData.WoundLevel && level != GameData.BootLevel) return;
            float debris = Percent("GetDebrisPercentage"), bandages = Percent("GetBandagesPercentage");
            _debrisStart = Mathf.Max(_debrisStart, debris);
            if (!Washing) return;
            if (!_tasksReady) { _tasksReady = true; _tasksAt = Time.unscaledTime; Log("Task start: debris " + debris + ", bandages " + bandages); LitterInfo(); return; }
            int total = level == GameData.StickLevel ? GameData.Sticks : level == GameData.WoundLevel ? GameData.Wounds : GameData.Boots;
            // The game counts down from 1. The player can take sticks before the wash starts, so 1 is the start, not the first value.
            float left = level == GameData.WoundLevel ? bandages : debris;
            // The player can throw both boots away before the wash starts. The game has a value only from the start of the wash, so it is 0 from the first read.
            if (level == GameData.BootLevel && _debrisStart < 0.4f && !(Logic.Has(Item.TrashCan) && (_thrown > 0 || Time.unscaledTime - _tasksAt > 3f))) return;
            bool sure = left == _taskBefore;    // the same value two times: not a value from a level that still loads
            _taskBefore = left;
            if (!sure) return;
            float part = 1f - left;
            int done = Mathf.Clamp(Mathf.RoundToInt(part * total), 0, total);
            if (level != GameData.WoundLevel)
            {
                // The game counts a stick or a boot when it leaves the dragon. It is thrown away only when it leaves the hand too.
                int taken = done;
                if (_litterHeld) done = Math.Max(0, done - 1);
                if (done != _taskWanted) { _taskWanted = done; _taskAt = Time.unscaledTime; }
                if (done == _tasksDone) return;
                // The hand can get the object a little after the game counts it, so wait when no throw was seen.
                if (_thrown == _thrownUsed && Time.unscaledTime - _taskAt < 1.5f) return;
                _thrownUsed = _thrown;
                Log("Litter: " + taken + " off the dragon, " + _thrown + " left the hand, in the hand: " + (_litterHeld ? G.Name(HeldTool) : "nothing"));
            }
            if (done == _tasksDone) return;
            _tasksDone = done;
            Log("Task: " + done + " / " + total + " (debris " + debris + ", bandages " + bandages + ")");
            int first = level == GameData.StickLevel ? Loc.Sticks : level == GameData.WoundLevel ? Loc.Wounds : Loc.Boots;
            for (int i = 0; i < done; i++) Run.Check(Loc.Case(_case, first + i));
            if (level == GameData.WoundLevel && done == total) Run.Check(Loc.Case(_case, Loc.AllWounds));
            if (level == GameData.StickLevel && done == total) Run.Check(Loc.Case(_case, Loc.AllSticks));
            if (level == GameData.BootLevel && done == total) Run.Check(Loc.Case(_case, Loc.AllBoots));
        }

        private void WatchLitter()
        {
            if (_case.Level != GameData.StickLevel && _case.Level != GameData.BootLevel) return;
            string tool = G.Name(HeldTool);
            bool held = tool == "ForestDebris" || tool == "Shoes";
            if (_litterHeld && !held) _thrown++;
            _litterHeld = held;
        }

        // Sticks and boots stay on the dragon until the player has the Trash Can.
        private void LitterInfo()
        {
            if (_case.Level == GameData.WoundLevel) return;
            string[] found = G.InScene("Interactable").Where(c => KindOf(c) == Kind.Litter).Select(c => G.PathOf(c.transform)).ToArray();
            bool free = Logic.Has(Item.TrashCan);
            Log("Litter: " + found.Length + " objects, " + (free ? "free" : "locked, no Trash Can") + (found.Length > 0 ? ", first " + found[0] : ""));
            if (!free) Toast(Lang.T("litter_locked", Lang.ItemName(Item.TrashCan)), 7f);
        }

        private static float Percent(string method) { object v = G.CallStatic(G.StateName, method); return v is float ? (float)v : 0f; }

        // With the stand and no sleeve, the game cannot finish the mount. The check needs only the stand: to take it out of the crate is enough.
        private bool MountAssembled()
        {
            bool built = Rose("BuiltMount") | Rose("PlacedMount"), taken = Rose("HasMountFrame");
            return built || Logic.HasStand(_case.Dragon) && !Logic.HasFullMount(_case.Dragon) && (taken || G.Name(HeldTool) == "Mount");
        }

        private bool Rose(string flag)
        {
            bool now = G.Flag(flag), before;
            bool known = _flagsSeen.TryGetValue(flag, out before);
            _flagsSeen[flag] = now;
            return known && now && !before;
        }
    }
}
