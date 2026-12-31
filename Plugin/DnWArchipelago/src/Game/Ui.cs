// All windows. IMGUI, drawn for a screen 1080 high and scaled.
using System;
using System.Collections.Generic;
using System.Linq;
using DnWArchipelago.Core;
using UnityEngine;

namespace DnWArchipelago.Game
{
    internal sealed partial class Client
    {
        private bool _windowOpen, _windowPaused, _curtain, _scrollToEnd;
        private LevelCase _selected, _select;    // _select: clicked, used at the next Update (IMGUI wants the same controls in one frame)
        private string _uiHost = "", _uiSlot = "", _uiPassword = "", _uiSay = "";
        private Vector2 _logScroll, _detailScroll;
        private float _timeBefore = 1f;
        private object _cursorTicket;
        private Behaviour _events;
        private float _w = 1920f;
        private const float H = 1080f;

        // Counters, read again twice a second.
        private float _nextCount;
        private int _left, _possible;
        private sealed class CaseInfo { public LevelCase Case; public bool Open; public int Total, Done, Possible; public List<string> Missing, Checks; }
        private readonly Dictionary<int, CaseInfo> _infos = new Dictionary<int, CaseInfo>();
        private CaseInfo _levelInfo;    // the level that runs, only while the window is open

        private bool InStart { get { return _scene == "StartScene"; } }

        private void UpdateUi()
        {
            if (_phase == Phase.Playing && Run != null && G.KeyPressed(_menuKey.Value)) { if (_windowOpen) CloseWindow(); else OpenWindow(); }
            else if (InStart && G.KeyPressed(_menuKey.Value)) _windowOpen = !_windowOpen;
            if (_windowPaused && _phase != Phase.Playing) CloseWindow();

            // The menu of the game must not get the clicks that are for our window.
            if (InStart && _windowOpen)
            {
                if (_events == null) _events = G.GetStatic("UnityEngine.EventSystems.EventSystem", "current") as Behaviour;
                if (_events != null) _events.enabled = false;
            }
            else if (_events != null) { _events.enabled = true; _events = null; }

            if (_select != null) { _selected = _select; _select = null; _detailScroll = Vector2.zero; _nextCount = 0f; }
            if (InStart && Active && Rate("mainmenu", 0.5f)) HideStoryButtons();
            if (Run == null || Time.unscaledTime < _nextCount) return;
            _nextCount = Time.unscaledTime + 0.5f;
            if (_phase == Phase.Playing) { _left = Run.MissingIn(_case).Count(); _possible = Run.PossibleIn(_case); _levelInfo = _windowOpen ? ReadCase(_case) : null; }
            else if (InStart && _windowOpen)
            {
                _open.Clear();
                foreach (LevelCase c in Logic.Cases) _infos[c.Id] = ReadCase(c);
                _runPossible = _open.Count; _runDone = Run.All.Count(Run.IsDone);
            }
        }

        // Checks of the run that are possible now. A check that several levels share counts once.
        private readonly HashSet<long> _open = new HashSet<long>();
        private int _runPossible, _runDone;

        private CaseInfo ReadCase(LevelCase c)
        {
            var i = new CaseInfo { Case = c, Missing = new List<string>(), Checks = new List<string>() };
            var need = new List<long>();
            var later = new List<string>();
            bool list = _selected == c || _phase == Phase.Playing;
            i.Open = Logic.IsOpen(c, need);
            long[] all = Run.ChecksOf(c).ToArray(), left = all.Where(id => !Run.IsDone(id)).OrderBy(id => id).ToArray();
            i.Total = all.Length; i.Done = all.Length - left.Length;
            foreach (long id in left)
            {
                bool can = Logic.CanDoIn(c, id, need);
                if (can && i.Open) { i.Possible++; _open.Add(id); }
                if (!list) continue;
                if (can && i.Open) { if (i.Checks.Count < 150) i.Checks.Add("<color=#ffd75e>" + Lang.LocationName(id) + "</color>"); }
                else if (later.Count < 150) later.Add("<color=#9a9a9a>" + Lang.LocationName(id) + "</color>");
            }
            i.Checks.AddRange(later);    // the possible checks are first
            i.Missing = need.Distinct().Select(id => Lang.ItemName(id)).ToList();
            return i;
        }

        private void HideStoryButtons()
        {
            foreach (Component menu in G.InScene("MenuMain"))
                foreach (string field in new[] { "continueObject", "newGameObject" })
                {
                    object o = G.Get(menu, field);
                    var go = o as GameObject ?? (o is Component ? ((Component)o).gameObject : null);
                    if (go != null && go.activeSelf) go.SetActive(false);
                }
        }

        // ------------------------------------------------------------ window in a level: the game waits

        private void OpenWindow()
        {
            _windowOpen = _windowPaused = _scrollToEnd = true;
            _detailScroll = Vector2.zero; _nextCount = 0f; _levelInfo = null;
            StopLook();
            _timeBefore = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            try { _cursorTicket = G.CallCursor(_hook); } catch (Exception e) { Log("Cursor: " + G.Inner(e)); }
        }

        private void CloseWindow()
        {
            _windowOpen = false;
            GUIUtility.keyboardControl = 0;
            if (!_windowPaused) return;
            StopLook();
            _windowPaused = false;
            Time.timeScale = _timeBefore;
            try { G.FreeCursor(_cursorTicket); } catch (Exception e) { Log("Cursor: " + G.Inner(e)); }
            _cursorTicket = null;
        }

        // The game keeps its last camera speed. With the time stopped, this speed never goes down and the camera turns for ever.
        private static void StopLook()
        {
            object look = G.GetStatic("LookController", "instance");
            if (look == null) return;
            G.Set(look, "smoothedLook", Vector2.zero);
            G.Set(look, "smoothingVelocity", Vector2.zero);
        }

        public static bool LookPrefix() { return !_self._windowPaused; }

        private void LateUi()
        {
            if (!_windowPaused) return;
            StopLook();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // ------------------------------------------------------------ drawing

        private GUIStyle _text, _small, _big, _button, _field, _toastStyle, _right, _percent, _badge;
        private Texture2D _white;

        private void Styles()
        {
            if (_white != null) return;
            _white = Texture2D.whiteTexture;
            _text = new GUIStyle(GUI.skin.label) { fontSize = 22, richText = true, wordWrap = true };
            _text.normal.textColor = Color.white;
            _small = new GUIStyle(_text) { fontSize = 19 };
            _big = new GUIStyle(_text) { fontSize = 38, fontStyle = FontStyle.Bold };
            _right = new GUIStyle(_text) { alignment = TextAnchor.UpperRight, fontSize = 24, fontStyle = FontStyle.Bold, wordWrap = false };
            _percent = new GUIStyle(_text) { alignment = TextAnchor.MiddleRight, fontSize = 20, fontStyle = FontStyle.Bold, wordWrap = false };
            _badge = new GUIStyle(_text) { alignment = TextAnchor.MiddleCenter, fontSize = 15, fontStyle = FontStyle.Bold, wordWrap = false };
            _badge.normal.textColor = Color.white;
            _toastStyle = new GUIStyle(_big) { fontSize = 30, alignment = TextAnchor.MiddleCenter };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 22, richText = true, wordWrap = true };
            _field = new GUIStyle(GUI.skin.textField) { fontSize = 24, alignment = TextAnchor.MiddleLeft };
        }

        private void Fill(Rect r, Color c) { Color old = GUI.color; GUI.color = c; GUI.DrawTexture(r, _white); GUI.color = old; }

        private void Shadow(Rect r, string text, GUIStyle style)
        {
            Color old = style.normal.textColor;
            style.normal.textColor = new Color(0, 0, 0, 0.9f);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), NoColor(text), style);
            style.normal.textColor = old;
            GUI.Label(r, text, style);
        }

        private static string NoColor(string s) { return System.Text.RegularExpressions.Regex.Replace(s, "</?color[^>]*>", ""); }

        public void OnGui()
        {
            Styles();
            Matrix4x4 before = GUI.matrix;
            float scale = Screen.height / H;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            _w = Screen.width / scale;
            GUI.depth = -1000;
            try
            {
                if (Touring) { DrawTour(); return; } // Measure
                if (_curtain || (_phase == Phase.Leaving && _menuAt > 0f)) Fill(new Rect(0, 0, _w, H), Color.black);
                if (InStart)
                {
                    if (_windowOpen) { if (Active) DrawLevels(); else DrawConnect(); }
                    else if (GUI.Button(new Rect(30, 30, 260, 56), Lang.T("title"), _button)) _windowOpen = true;
                }
                else if (_windowOpen && _phase == Phase.Playing) DrawInLevel();
                if (Active && !_windowOpen)
                {
                    if (_showChat.Value) DrawChat();
                    if (_showCounter.Value && _phase == Phase.Playing) DrawCounter();
                    if (_showPercent.Value && _phase == Phase.Playing && _case.HasWash && Event.current.type == EventType.Repaint) DrawPercent();
                }
                if (_toast != null && Time.unscaledTime < _toastUntil)
                {
                    var r = new Rect(_w / 2 - 500, 130, 1000, 80);
                    Fill(r, new Color(0, 0, 0, 0.6f));
                    GUI.Label(r, _toast, _toastStyle);
                }
            }
            finally { GUI.matrix = before; }
        }

        // Bottom left, read only.
        private void DrawChat()
        {
            const float width = 640f;
            int count = Mathf.Clamp(_chatLines.Value, 1, 20);
            float y = H - 30f;
            for (int i = _lines.Count - 1, n = 0; i >= 0 && n < count; i--, n++)
            {
                string text = _lines[i].Rich;
                float h = _small.CalcHeight(new GUIContent(text), width - 16);
                y -= h;
                if (y < H * 0.45f) break;
                Fill(new Rect(20, y, width, h), new Color(0, 0, 0, _lines[i].Mine ? 0.6f : 0.4f));
                Shadow(new Rect(28, y, width - 16, h), text, _small);
            }
            if (_ap.State != LinkState.Online) Shadow(new Rect(28, y - 32, width, 30), "<color=#ff8866>" + Lang.T("waiting") + "</color>", _small);
        }

        // Top right.
        private void DrawCounter()
        {
            var r = new Rect(_w - 580, 20, 560, _left == 0 ? 44 : 78);
            Fill(r, new Color(0, 0, 0, 0.45f));
            string text = _left == 0 ? "<color=#7ee07e>" + Lang.T("remaining_none") + "</color>"
                : Lang.T("remaining", _left) + "\n" + (_possible > 0 ? "<color=#ffd75e>" + Lang.T("remaining_possible", _possible) + "</color>" : "<color=#b0b0b0>" + Lang.T("nothing_left") + "</color>");
            Shadow(new Rect(r.x + 8, r.y + 6, r.width - 20, r.height), text, _right);
        }

        // On the clean bar of the game, at its right end. The value is the one of the bar itself.
        private void DrawPercent()
        {
            object bar = G.Get(Bars, "cleanBar");
            var panel = G.Get(bar, "panel") as GameObject;
            if (bar == null || !_bars.gameObject.activeInHierarchy || (panel != null && !panel.activeInHierarchy)) return;
            float value = Mathf.Floor(Mathf.Clamp01(G.Float(bar, "_progressTarget")) * 1000f + 0.01f) / 10f;
            Rect r;
            bool shown = BarRect(G.Get(bar, "_rectTransform") as RectTransform, out r);
            if (shown != _barShown) { _barShown = shown; if (Rate("barplace", 1f)) Log("Clean bar: " + r + (shown ? ", shown" : ", hidden")); }
            if (shown) Shadow(new Rect(r.xMax - 170, r.center.y - 17, 158, 34), value.ToString("0.0") + " %", _percent);
        }
        private bool _barShown;

        // The place of the bar on the screen. The game hides the bars when it moves them above the screen, so the text moves with them.
        // If the place cannot be read: the place seen in the game (centre, 45 of 1080 from the top), only during the wash.
        private bool BarRect(RectTransform t, out Rect r)
        {
            r = new Rect(_w / 2 - 398, 32, 796, 26);
            bool wash = _dragonState == "WaitingOnBeingWashed";
            if (t == null) return wash;
            t.GetWorldCorners(_corners);
            float scale = Screen.height / H;
            var real = Rect.MinMaxRect(_corners[0].x / scale, H - _corners[2].y / scale, _corners[2].x / scale, H - _corners[0].y / scale);
            if (real.width < 300f || real.width > _w || real.height < 10f || real.height > 80f || real.xMin < 0f || real.xMax > _w) return wash;
            r = real;
            return r.center.y > 0f && r.center.y < H;
        }
        private readonly Vector3[] _corners = new Vector3[4];

        private string StatusText()
        {
            switch (_ap.State)
            {
                case LinkState.Online: return "<color=#7ee07e>" + Lang.T("online", _ap.Player) + "</color>";
                case LinkState.Connecting: return Lang.T("connecting");
                case LinkState.Waiting: return "<color=#ff8866>" + Lang.T("waiting") + "</color>";
                default: return Lang.T("offline");
            }
        }

        // ------------------------------------------------------------ connection

        private void DrawConnect()
        {
            var r = new Rect(_w / 2 - 420, 250, 840, 500);
            Fill(new Rect(0, 0, _w, H), new Color(0, 0, 0, 0.6f));
            Fill(r, new Color(0.08f, 0.1f, 0.14f, 1f));
            GUI.Label(new Rect(r.x + 30, r.y + 20, 500, 50), Lang.T("title"), _big);
            _uiHost = Row(r, 90, "host", _uiHost, false);
            _uiSlot = Row(r, 160, "name", _uiSlot, false);
            _uiPassword = Row(r, 230, "password", _uiPassword, true);
            bool busy = _ap.State == LinkState.Connecting;
            GUI.enabled = !busy && _uiSlot.Trim().Length > 0 && _uiHost.Trim().Length > 0;
            if (GUI.Button(new Rect(r.x + 30, r.y + 320, 370, 60), Lang.T(busy ? "connecting" : "connect"), _button))
            {
                _uiHost = ApConnection.CleanHost(_uiHost);
                _host.Value = _uiHost; _slot.Value = _uiSlot.Trim(); _password.Value = _uiPassword;
                Log("Connect to " + _uiHost + " as " + _uiSlot.Trim());
                _ap.Connect(_uiHost, _uiSlot, _uiPassword);
            }
            GUI.enabled = true;
            if (GUI.Button(new Rect(r.x + 440, r.y + 320, 370, 60), Lang.T("close"), _button)) _windowOpen = false;
            if (!string.IsNullOrEmpty(_ap.Error)) GUI.Label(new Rect(r.x + 30, r.y + 395, 780, 90), "<color=#ff8866>" + _ap.Error.Replace('<', '(').Replace('>', ')') + "</color>", _text);
        }

        private string Row(Rect r, float y, string label, string value, bool secret)
        {
            GUI.Label(new Rect(r.x + 30, r.y + y + 10, 200, 40), Lang.T(label), _text);
            var field = new Rect(r.x + 230, r.y + y, 440, 50);
            value = secret ? GUI.PasswordField(field, value, '*', 100, _field) : GUI.TextField(field, value, 200, _field);
            if (GUI.Button(new Rect(r.x + 680, r.y + y, 130, 50), Lang.T("paste"), _button)) value = (GUIUtility.systemCopyBuffer ?? "").Trim().Split('\n')[0].Trim();
            return value;
        }

        // ------------------------------------------------------------ level menu

        private void DrawLevels()
        {
            Fill(new Rect(0, 0, _w, H), new Color(0.05f, 0.07f, 0.1f, 1f));
            GUI.Label(new Rect(40, 20, 500, 50), Lang.T("title"), _big);
            GUI.Label(new Rect(40, 75, 900, 32), StatusText(), _text);
            GUI.Label(new Rect(_w - 900, 14, 860, 34), GoalText(), _right);
            GUI.Label(new Rect(_w - 900, 48, 860, 34), Lang.T("run_checks", _runDone, Run.All.Count), _right);
            GUI.Label(new Rect(_w - 900, 82, 860, 34), (_runPossible > 0 ? "<color=#ffd75e>" : "<color=#ffffff>") + Lang.T("run_possible", _runPossible) + "</color>", _right);
            if (Run.Save.PendingRefills > 0) GUI.Label(new Rect(_w - 900, 116, 860, 34), Lang.T("refill_wait", Run.Save.PendingRefills), _right);

            float top = 125f, cell = (_w - 80f) / 5f;
            for (int d = 0; d < 3; d++)
            {
                GUI.Label(new Rect(40, top, 400, 34), "<b>" + Dragons.Names[d] + "</b>", _text);
                for (int n = 1; n <= 5; n++)
                {
                    LevelCase[] group = Logic.Cases.Where(c => c.Dragon == d && c.Number == n).ToArray();
                    float w = (cell - 12f) / Math.Max(1, group.Length);
                    for (int i = 0; i < group.Length; i++) CaseButton(new Rect(40 + (n - 1) * cell + i * w, top + 36, w - 4, 104), group[i]);
                }
                top += 145f;
            }
            GUI.Label(new Rect(40, top, _w - 80, 30), Lang.T("legend"), _small);
            top += 40f;

            float half = (_w - 100f) / 2f, bottom = H - 80f;
            DrawDetails(new Rect(40, top, half, bottom - top));
            DrawLog(new Rect(60 + half, top, half, bottom - top));

            if (GUI.Button(new Rect(40, H - 66, 260, 50), Lang.T("game_options"), _button)) _windowOpen = false;
            DrawTourButton(new Rect(320, H - 66, 400, 50)); // Measure
            DrawSceneTestButton(new Rect(740, H - 66, 300, 50)); // SceneTest
            if (GUI.Button(new Rect(_w - 580, H - 66, 260, 50), Lang.T("disconnect"), _button)) { _ap.Disconnect(); _lines.Clear(); LoadScene("StartScene"); }
            if (GUI.Button(new Rect(_w - 300, H - 66, 260, 50), Lang.T("quit"), _button)) Application.Quit();
        }

        private void CaseButton(Rect r, LevelCase c)
        {
            CaseInfo i;
            if (!_infos.TryGetValue(c.Id, out i)) return;
            Color color = !i.Open ? new Color(0.4f, 0.4f, 0.4f) : i.Done == i.Total ? new Color(0.4f, 0.9f, 0.4f) : i.Possible > 0 ? new Color(1f, 0.85f, 0.3f) : Color.white;
            if (c == _selected) Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(0.4f, 0.7f, 1f));
            Color old = GUI.backgroundColor;
            GUI.backgroundColor = color;
            string name = Lang.CaseName(c).Replace(" (", "\n(");
            if (GUI.Button(r, "<size=" + (c.Suffix.Length > 0 ? 15 : 22) + ">" + name + "</size>\n<size=17>" + i.Done + " / " + i.Total + "</size>" + (Run.IsCompleted(c) ? "\n<size=17> </size>" : ""), _button)) _select = c;    // the empty line keeps the place of the mark
            GUI.backgroundColor = old;
            if (!Run.IsCompleted(c)) return;
            var badge = new Rect(r.x + 4, r.yMax - 24, r.width - 8, 22);
            Fill(badge, new Color(0.8f, 0f, 0.5f, 1f));    // no other state of a level uses this colour
            GUI.Label(badge, Lang.T("finished"), _badge);
        }

        private void DrawDetails(Rect r)
        {
            Fill(r, new Color(0.1f, 0.13f, 0.18f, 1f));
            CaseInfo i;
            if (_selected == null || !_infos.TryGetValue(_selected.Id, out i)) { GUI.Label(new Rect(r.x + 20, r.y + 16, r.width - 40, 40), Lang.T("choose"), _text); return; }
            GUI.Label(new Rect(r.x + 20, r.y + 8, r.width - 260, 34), "<b>" + Lang.CaseName(_selected) + "</b>" + (Run.IsCompleted(_selected) ? "  <color=#ff80d0><b>" + Lang.T("finished") + "</b></color>" : ""), _text);
            GUI.Label(new Rect(r.x + 20, r.y + 42, r.width - 260, 34), Lang.T("case_checks", i.Done, i.Total) + ", " + Lang.T("case_possible", i.Possible), _text);
            GUI.enabled = i.Open && _phase == Phase.None;
            if (GUI.Button(new Rect(r.xMax - 230, r.y + 10, 210, 60), Lang.T(i.Open ? "play" : "locked"), _button)) { Launch(_selected); GUI.enabled = true; return; }
            GUI.enabled = true;
            DrawChecks(new Rect(r.x + 20, r.y + 80, r.width - 30, r.height - 90), i);
        }

        private void DrawChecks(Rect r, CaseInfo i)
        {
            var lines = new List<string>();
            if (i.Missing.Count > 0) lines.Add("<color=#ff9977>" + Lang.T("case_missing", string.Join(", ", i.Missing.ToArray())) + "</color>");
            lines.AddRange(i.Checks);
            GUILayout.BeginArea(r);
            _detailScroll = GUILayout.BeginScrollView(_detailScroll);
            foreach (string s in lines) GUILayout.Label(s, _small);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private string GoalText()
        {
            string key = Run.Options.Goal == Goal.NumberLevels ? "goal_levels" : Run.Options.Goal == Goal.AnyRomance ? "goal_any" : Run.Options.Goal == Goal.AllRomances ? "goal_all" : "goal_one";
            string text = Lang.T(key, Run.GoalProgress, Run.GoalTotal, Lang.CaseName(GameData.CaseById(Ending.All[Mathf.Clamp(Run.Options.SpecificRoute, 0, 3)].CaseId)));
            return Run.IsGoalDone ? "<color=#7ee07e>" + Lang.T("goal_done") + "</color>" : text;
        }

        // ------------------------------------------------------------ messages

        private void DrawLog(Rect r)
        {
            Fill(r, new Color(0.1f, 0.13f, 0.18f, 1f));
            GUILayout.BeginArea(new Rect(r.x + 15, r.y + 10, r.width - 20, r.height - 80));
            _logScroll = GUILayout.BeginScrollView(_logScroll);
            foreach (LogLine line in _lines) GUILayout.Label("<color=#808080>" + line.Time.ToString("HH:mm") + "</color> " + line.Rich, _small);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            if (_scrollToEnd && Event.current.type == EventType.Repaint) { _logScroll.y = 1e6f; _scrollToEnd = false; }

            bool enter = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter) && GUI.GetNameOfFocusedControl() == "say";
            GUI.enabled = _ap.State == LinkState.Online;
            GUI.SetNextControlName("say");
            _uiSay = GUI.TextField(new Rect(r.x + 15, r.yMax - 60, r.width - 330, 48), _uiSay, 400, _field);
            if (_uiSay.Length == 0) GUI.Label(new Rect(r.x + 25, r.yMax - 52, r.width - 340, 34), "<color=#808080>" + Lang.T("say_info") + "</color>", _small);
            bool send = GUI.Button(new Rect(r.xMax - 305, r.yMax - 60, 140, 48), Lang.T("send"), _button);
            if (GUI.Button(new Rect(r.xMax - 155, r.yMax - 60, 140, 48), Lang.T("hint"), _button)) _uiSay = _uiSay.StartsWith("!", StringComparison.Ordinal) ? _uiSay : "!hint " + _uiSay;
            GUI.enabled = true;
            if ((send || enter) && _uiSay.Trim().Length > 0) { _ap.Say(_uiSay.Trim()); _uiSay = ""; if (enter) Event.current.Use(); }
        }

        private void DrawInLevel()
        {
            Fill(new Rect(0, 0, _w, H), new Color(0, 0, 0, 0.5f));
            var r = new Rect(_w / 2 - 800, 120, 1600, 840);
            Fill(r, new Color(0.05f, 0.07f, 0.1f, 0.97f));
            GUI.Label(new Rect(r.x + 25, r.y + 15, 1550, 50), Lang.T("title") + " - " + Lang.CaseName(_case), _big);
            GUI.Label(new Rect(r.x + 25, r.y + 80, 850, 32), StatusText(), _text);
            GUI.Label(new Rect(r.x + 25, r.y + 115, 1550, 32), GoalText() + "     " + Lang.T("remaining", _left) + "     " + Lang.T("remaining_possible", _possible), _text);
            var left = new Rect(r.x + 25, r.y + 160, 765, 560);
            Fill(left, new Color(0.1f, 0.13f, 0.18f, 1f));
            GUI.Label(new Rect(left.x + 15, left.y + 8, 735, 30), Lang.T("list_info"), _small);
            if (_levelInfo != null) DrawChecks(new Rect(left.x + 15, left.y + 44, 740, 508), _levelInfo);
            DrawLog(new Rect(r.x + 810, r.y + 160, 765, 560));
            if (GUI.Button(new Rect(r.x + 25, r.y + 735, 300, 56), Lang.T("resume"), _button)) CloseWindow();
            else if (GUI.Button(new Rect(r.x + 345, r.y + 735, 380, 56), Lang.T("restart"), _button)) Launch(_case);
            else if (GUI.Button(new Rect(r.x + 745, r.y + 735, 530, 56), Lang.T("back"), _button)) { CloseWindow(); LeaveLevel(); SetPhase(Phase.Leaving); BackToMenu(0f); }
            GUI.Label(new Rect(r.x + 25, r.y + 798, 1550, 32), Lang.T("back_info"), _small);
        }
    }
}
