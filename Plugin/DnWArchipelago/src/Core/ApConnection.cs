// The connection to the Archipelago server, with Archipelago.MultiClient.Net.
// The network runs on other threads. Everything for the game goes through a queue, read by Pump() on the main thread.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.BounceFeatures.DeathLink;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.MessageLog.Messages;
using Archipelago.MultiClient.Net.MessageLog.Parts;

namespace DnWArchipelago.Core
{
    public enum LinkState { Offline, Connecting, Online, Waiting }

    /// <summary>One line of the Archipelago log.</summary>
    public sealed class LogLine
    {
        public string Rich, Plain;  // Rich has Unity <color> tags
        public bool Mine;           // sent by or to this player
        public DateTime Time = DateTime.Now;
    }

    public sealed class ApConnection
    {
        private static readonly Version ProtocolVersion = new Version(0, 6, 8);

        private readonly ConcurrentQueue<Action> _queue = new ConcurrentQueue<Action>();
        private readonly string _saveFolder;
        private ArchipelagoSession _session;
        private int _attempt;               // changes at each connection, so old events are ignored
        private string _host, _name, _password;
        private DateTime _retryAt = DateTime.MaxValue;
        private int _retries;
        private volatile bool _plainSocket;  // the compressed socket did not work here: use the one of the library

        public LinkState State { get; private set; }
        public Run Run { get; private set; }
        public string Player { get { return _name; } }
        public string Error { get; private set; }

        public event Action<Run> RunStarted;
        public event Action<LogLine> Message;
        public event Action<string> Death;
        public event Action<string> Diagnostic;     // for the log file

        public ApConnection(string saveFolder) { _saveFolder = saveFolder; }

        // ------------------------------------------------------------ main thread

        public void Connect(string host, string name, string password)
        {
            if (State == LinkState.Connecting) return;
            Close();
            Run = null;
            _host = CleanHost(host); _name = (name ?? "").Trim(); _password = password ?? "";
            _retries = 0;
            _plainSocket = false;
            Error = null;
            Start();
        }

        public void Disconnect()
        {
            SaveNow();
            Close();
            Run = null;
            State = LinkState.Offline;
        }

        public void Say(string text)
        {
            ArchipelagoSession s = _session;
            if (State != LinkState.Online || string.IsNullOrEmpty(text)) return;
            Background(() => s.Say(text));
        }

        /// <summary>Call this each frame.</summary>
        public void Pump()
        {
            Action a;
            for (int i = 0; i < 200 && _queue.TryDequeue(out a); i++) a();
            // With Mono, a server that stops gives a socket error but no "closed" event.
            if (State == LinkState.Online && !_session.Socket.Connected) Lost("the server is not there");
            if (State == LinkState.Online && Run != null)
            {
                var items = _session.Items.AllItemsReceived;
                if (items.Count > Run.ReceivedCount) Run.UpdateItems(items.Select(x => x.ItemId).ToList());
            }
            if (State == LinkState.Waiting && DateTime.UtcNow >= _retryAt) Start();
            if (Run != null && Run.Save.Dirty) SaveNow();
        }

        public void SaveNow()
        {
            if (Run == null) return;
            try { Run.Save.Write(); }
            catch (Exception e) { Run.Save.Dirty = false; Log("Save failed: " + e.Message); }
        }

        /// <summary>"archipelago.gg:12345", also when the player pastes "/connect name:pass@host:port" or "archipelago://...".</summary>
        public static string CleanHost(string host)
        {
            host = (host ?? "").Trim();
            if (host.StartsWith("/connect ", StringComparison.OrdinalIgnoreCase)) host = host.Substring(9).Trim();
            if (host.StartsWith("archipelago://", StringComparison.OrdinalIgnoreCase)) host = host.Substring(14);
            int at = host.LastIndexOf('@');
            if (at >= 0) host = host.Substring(at + 1);
            return host.TrimEnd('/');
        }

        // ------------------------------------------------------------ connection

        private void Start()
        {
            int attempt = ++_attempt;
            State = LinkState.Connecting;
            string host = _host, name = _name, password = _password;
            Background(() => Login(attempt, host, name, password), e => Post(attempt, () => Failed(e.Message, true)));
        }

        private void Login(int attempt, string host, string name, string password)
        {
            int port = 38281;
            string h = host;
            int scheme = h.IndexOf("://", StringComparison.Ordinal);
            int colon = h.LastIndexOf(':');
            int parsed;
            if (colon > scheme && int.TryParse(h.Substring(colon + 1), out parsed)) { port = parsed; h = h.Substring(0, colon); }
            CompressedSocket socket;
            ArchipelagoSession session = CreateSession(attempt, h, port, out socket);

            session.MessageLog.OnMessageReceived += m => { LogLine line = Format(session, m); Post(attempt, () => { if (Message != null) Message(line); }); };
            session.Socket.ErrorReceived += (e, message) => Post(attempt, () => Log("Socket error: " + message));
            session.Socket.SocketClosed += reason => Post(attempt, () => Lost(reason));
            session.Locations.CheckedLocationsUpdated += ids => { long[] list = ids.ToArray(); Post(attempt, () => { if (Run != null) Run.ServerChecked(list); }); };

            LoginResult result = session.TryConnectAndLogin(GameData.GameName, name, ItemsHandlingFlags.AllItems, ProtocolVersion, null, null, password.Length > 0 ? password : null, true);
            var ok = result as LoginSuccessful;
            if (ok == null)
            {
                var bad = (LoginFailure)result;
                bool refused = bad.ErrorCodes != null && bad.ErrorCodes.Length > 0;
                if (!refused && socket != null && socket.Unusable)
                {
                    string problem = socket.Problem;
                    _plainSocket = true;
                    Try(() => socket.DisconnectAsync());
                    _queue.Enqueue(() => Log("Compressed connection not possible (" + problem + "). Connection without compression."));
                    Login(attempt, host, name, password);
                    return;
                }
                string text = string.Join(" ", bad.Errors.Distinct().ToArray());
                Try(() => session.Socket.DisconnectAsync());
                Post(attempt, () => Failed(text, !refused));
                return;
            }
            string how = socket == null ? "no compression" : (socket.Compressed ? "compressed" : "no compression") + (socket.Secure ? ", TLS" : "");
            Post(attempt, () => Log("Connection: " + how));
            string seed = session.RoomState.Seed;
            long[] all = session.Locations.AllLocations.ToArray(), done = session.Locations.AllLocationsChecked.ToArray();
            SlotOptions options = SlotOptions.Parse(ok.SlotData);
            if (options.DeathLink)
            {
                DeathLinkService death = session.CreateDeathLinkService();
                death.OnDeathLinkReceived += d => { string from = d.Source; Post(attempt, () => { if (Death != null) Death(from); }); };
                death.EnableDeathLink();
            }
            Post(attempt, () => Connected(session, seed, options, all, done));
        }

        private ArchipelagoSession CreateSession(int attempt, string host, int port, out CompressedSocket socket)
        {
            socket = null;
            if (!_plainSocket)
            {
                try
                {
                    int scheme = host.IndexOf("://", StringComparison.Ordinal);
                    bool? secure = scheme < 0 ? (bool?)null : host.StartsWith("wss", StringComparison.OrdinalIgnoreCase);
                    var mine = new CompressedSocket(scheme < 0 ? host : host.Substring(scheme + 3), port, secure);
                    ArchipelagoSession session = mine.CreateSession();
                    // A message that cannot be read: the next connection has no compression.
                    mine.SocketClosed += r => { if (mine.Unusable) _plainSocket = true; };
                    socket = mine;
                    return session;
                }
                catch (Exception e) { _plainSocket = true; Post(attempt, () => Log("Compressed connection not possible: " + e)); }
            }
            return ArchipelagoSessionFactory.CreateSession(host, port);
        }

        private void Connected(ArchipelagoSession session, string seed, SlotOptions options, long[] all, long[] done)
        {
            _session = session;
            State = LinkState.Online;
            Error = null;
            _retries = 0;
            if (Run != null && Run.Save.Seed == seed)
            {
                Run.AddChecked(done);           // same run after a lost connection
                Resend(done);
                if (Run.IsGoalDone) SendGoal();
                Log("Reconnected.");
                return;
            }
            RunSave save = RunSave.Open(_saveFolder, seed, _name);
            var run = new Run(options, save, all, done);
            run.ChecksMade += Send;
            run.GoalReached += SendGoal;
            Run = run;
            Resend(done);
            Log("Connected. World " + options.WorldVersion + ", " + all.Length + " checks, " + done.Length + " done, goal " + options.Goal);
            if (RunStarted != null) RunStarted(run);
            run.CheckGoal();
        }

        // Checks made while the server was away.
        private void Resend(long[] serverChecked)
        {
            var known = new HashSet<long>(serverChecked);
            long[] late = Run.Save.Checked.Where(id => Run.All.Contains(id) && !known.Contains(id)).ToArray();
            if (late.Length > 0) Send(late);
        }

        private void Send(long[] ids)
        {
            ArchipelagoSession s = _session;
            if (State != LinkState.Online || s == null) return; // Resend() does it after the next connection
            Background(() => s.Locations.CompleteLocationChecks(ids));
        }

        private void SendGoal()
        {
            ArchipelagoSession s = _session;
            if (State != LinkState.Online || s == null) return;
            if (!Run.Save.GoalSent) { Run.Save.GoalSent = true; Run.Save.Dirty = true; Log("Goal reached."); }
            Background(() => s.SetGoalAchieved());
        }

        private void Failed(string text, bool network)
        {
            Error = text;
            Log("Connection failed: " + text);
            if (Run != null && network) Wait(); else State = LinkState.Offline;
        }

        private void Lost(string reason)
        {
            if (State != LinkState.Online) return;
            Log("Connection lost: " + reason);
            _attempt++;
            _session = null;
            Wait();
        }

        private void Wait()
        {
            State = LinkState.Waiting;
            _retryAt = DateTime.UtcNow.AddSeconds(Math.Min(60, 5 * (1 << Math.Min(4, _retries++))));
        }

        private void Close()
        {
            _attempt++;
            ArchipelagoSession s = _session;
            _session = null;
            State = LinkState.Offline;
            if (s != null) Background(() => s.Socket.DisconnectAsync());
        }

        // ------------------------------------------------------------ helpers

        private void Post(int attempt, Action a) { _queue.Enqueue(() => { if (attempt == _attempt) a(); }); }
        private void Log(string text) { if (Diagnostic != null) Diagnostic(text); }
        private static void Try(Action a) { try { a(); } catch (Exception) { } }

        private void Background(Action a, Action<Exception> failed = null)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try { a(); }
                catch (Exception e) { if (failed != null) failed(e); else _queue.Enqueue(() => Log("Network: " + e.Message)); }
            });
        }

        // The names of our own items and checks are shown in the player's language.
        private static bool IsOurGame(ArchipelagoSession session, int slot)
        {
            var player = session.Players.GetPlayerInfo(slot);
            return player != null && player.Game == GameData.GameName;
        }

        /// <summary>The messages have a dark background: a dark colour becomes a light one of the same tint.</summary>
        public static string Readable(int r, int g, int b)
        {
            const double wanted = 150;
            double max = Math.Max(1, Math.Max(r, Math.Max(g, b))), x = r, y = g, z = b;
            if (0.3 * x + 0.59 * y + 0.11 * z < wanted) { x *= 255 / max; y *= 255 / max; z *= 255 / max; }
            double light = 0.3 * x + 0.59 * y + 0.11 * z;
            double white = light < wanted ? (wanted - light) / (255 - light) : 0;
            return string.Format("{0:X2}{1:X2}{2:X2}", (int)(x + (255 - x) * white), (int)(y + (255 - y) * white), (int)(z + (255 - z) * white));
        }

        private static LogLine Format(ArchipelagoSession session, LogMessage message)
        {
            var rich = new StringBuilder();
            var plain = new StringBuilder();
            foreach (MessagePart part in message.Parts)
            {
                string text = part.Text;
                var item = part as ItemMessagePart;
                var place = part as LocationMessagePart;
                if (Lang.Code != "en")
                {
                    if (item != null && IsOurGame(session, item.Player)) text = Lang.ItemName(item.ItemId, text);
                    if (place != null && IsOurGame(session, place.Player)) text = Lang.LocationName(place.LocationId, text);
                }
                plain.Append(text);
                string safe = text.Replace('<', '\u2039').Replace('>', '\u203a');
                if (part.Type == MessagePartType.Text) rich.Append(safe);
                else rich.Append("<color=#" + Readable(part.Color.R, part.Color.G, part.Color.B) + ">" + safe + "</color>");
            }
            var send = message as ItemSendLogMessage;
            return new LogLine { Rich = rich.ToString(), Plain = plain.ToString(), Mine = send != null && send.IsRelatedToActivePlayer };
        }
    }
}
