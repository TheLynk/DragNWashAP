// A connection to the Archipelago server with message compression (WebSocket, RFC 6455, with permessage-deflate, RFC 7692).
// The ClientWebSocket of Mono has no compression, and the server warns that connections without it may stop working.
// This class takes the place of the socket of Archipelago.MultiClient.Net. If it cannot connect, the mod uses that one again.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Reflection;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Converters;
using Archipelago.MultiClient.Net.Helpers;
using Newtonsoft.Json;

namespace DnWArchipelago.Core
{
    public sealed class CompressedSocket : IArchipelagoSocketHelper
    {
        private const int Timeout = 3500;               // ms, the library gives up after 4 s
        private const int MaxMessage = 256 * 1024 * 1024;
        private static readonly JsonConverter Converter = new ArchipelagoPacketConverter();

        public event ArchipelagoSocketHelperDelagates.PacketReceivedHandler PacketReceived;
        public event ArchipelagoSocketHelperDelagates.PacketsSentHandler PacketsSent;
        public event ArchipelagoSocketHelperDelagates.ErrorReceivedHandler ErrorReceived;
        public event ArchipelagoSocketHelperDelagates.SocketClosedHandler SocketClosed;
        public event ArchipelagoSocketHelperDelagates.SocketOpenedHandler SocketOpened;

        private readonly object _writeLock = new object();
        private readonly RandomNumberGenerator _random = RandomNumberGenerator.Create();
        private TcpClient _tcp;
        private Stream _stream;
        private Inflater _inflater;                     // null = the server refused the compression
        private volatile bool _open, _opened, _reached, _broken;
        private int _closed;

        public Uri Uri { get; private set; }
        public bool Connected { get { return _open; } }
        public bool Compressed { get { return _inflater != null; } }
        public bool Secure { get; private set; }
        /// <summary>The server is there, but this class could not speak with it: use the socket of the library.</summary>
        public bool Unusable { get { return _broken || _reached && !_opened; } }
        public string Problem { get; private set; }

        public CompressedSocket(string host, int port, bool? secure)
        {
            _host = host; _port = port; _secure = secure;
            Uri = new UriBuilder(secure == false ? "ws" : "wss", host, port).Uri;
        }

        private readonly string _host;
        private readonly int _port;
        private readonly bool? _secure;                 // null = try with TLS, then without

        // ------------------------------------------------------------ connection

        public Task ConnectAsync() { return Task.Run((Action)Connect); }

        private void Connect()
        {
            IPEndPoint known = null;
            var errors = new List<Exception>();
            foreach (bool secure in _secure.HasValue ? new[] { _secure.Value } : new[] { true, false })
            {
                try
                {
                    Open(secure, ref known);
                    Secure = secure;
                    if (_closed != 0) { Drop(); return; }    // the library did not wait
                    _open = _opened = true;
                    if (SocketOpened != null) SocketOpened();
                    new Thread(ReadLoop) { IsBackground = true, Name = "Archipelago" }.Start();
                    return;
                }
                catch (Exception e) { errors.Add(e); Drop(); }
            }
            Problem = string.Join(" / ", errors.Select(e => e.Message).ToArray());
            var all = new AggregateException(errors);
            Error(all);
            throw all;
        }

        private void Open(bool secure, ref IPEndPoint known)
        {
            if (known == null) { _tcp = new TcpClient(); _tcp.Connect(_host, _port); }
            else { _tcp = new TcpClient(known.AddressFamily); _tcp.Connect(known); }
            known = (IPEndPoint)_tcp.Client.RemoteEndPoint;
            _reached = true;
            _tcp.NoDelay = true;
            _tcp.ReceiveTimeout = _tcp.SendTimeout = Timeout;
            _stream = _tcp.GetStream();
            if (secure)
            {
                var tls = new SslStream(_stream, false);    // the default check of the certificate
                _stream = tls;
                tls.AuthenticateAsClient(_host, null, SslProtocols.Tls12, false);
            }
            Handshake();
            _tcp.ReceiveTimeout = 0;                        // the server can be silent for a long time
        }

        private void Handshake()
        {
            var bytes = new byte[16];
            _random.GetBytes(bytes);
            string key = Convert.ToBase64String(bytes);
            string name = _host.IndexOf(':') >= 0 && _host[0] != '[' ? "[" + _host + "]" : _host;
            byte[] request = Encoding.ASCII.GetBytes("GET / HTTP/1.1\r\nHost: " + name + ":" + _port + "\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n" +
                "Sec-WebSocket-Key: " + key + "\r\nSec-WebSocket-Version: 13\r\nSec-WebSocket-Extensions: permessage-deflate; client_max_window_bits\r\n\r\n");
            _stream.Write(request, 0, request.Length);
            _stream.Flush();

            var text = new StringBuilder();
            while (text.Length < 4 || text.ToString(text.Length - 4, 4) != "\r\n\r\n")
            {
                int b = _stream.ReadByte();
                if (b < 0) throw new IOException("the server closed the connection");
                text.Append((char)b);
                if (text.Length > 16384) throw new IOException("the answer of the server is too long");
            }
            string[] lines = text.ToString().Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
            string[] status = lines[0].Split(' ');
            if (status.Length < 2 || status[1] != "101") throw new IOException("the server answered: " + lines[0]);
            string accept = "", extensions = "";
            foreach (string line in lines.Skip(1))
            {
                int colon = line.IndexOf(':');
                if (colon < 0) continue;
                string header = line.Substring(0, colon).Trim().ToLowerInvariant(), value = line.Substring(colon + 1).Trim();
                if (header == "sec-websocket-accept") accept = value;
                if (header == "sec-websocket-extensions") extensions += (extensions.Length > 0 ? "," : "") + value;
            }
            using (SHA1 sha = SHA1.Create())
                if (accept != Convert.ToBase64String(sha.ComputeHash(Encoding.ASCII.GetBytes(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")))) throw new IOException("wrong answer of the server");
            _inflater = null;
            if (extensions.Length == 0) return;
            if (extensions.IndexOf(',') >= 0 || extensions.Split(';')[0].Trim().ToLowerInvariant() != "permessage-deflate") throw new IOException("unknown extension: " + extensions);
            _inflater = new Inflater();
        }

        // ------------------------------------------------------------ receive

        private void ReadLoop()
        {
            string reason = "";
            try
            {
                var message = new MemoryStream();
                bool compressed = false;
                while (true)
                {
                    byte[] head = Read(2);
                    bool last = (head[0] & 0x80) != 0, deflated = (head[0] & 0x40) != 0;
                    int code = head[0] & 15;
                    long length = head[1] & 127;
                    if ((head[0] & 0x30) != 0 || (head[1] & 0x80) != 0) throw new InvalidDataException("bad frame");
                    if (length == 126) { byte[] b = Read(2); length = b[0] << 8 | b[1]; }
                    else if (length == 127) { length = 0; foreach (byte b in Read(8)) length = length << 8 | b; }
                    if (length < 0 || length + message.Length > MaxMessage) throw new InvalidDataException("the message is too long");
                    byte[] data = Read((int)length);
                    if (code == 8)
                    {
                        if (data.Length > 2) reason = Encoding.UTF8.GetString(data, 2, data.Length - 2);
                        try { Write(8, data.Take(2).ToArray()); } catch (Exception) { }
                        break;
                    }
                    if (code == 9) { Write(10, data); continue; }
                    if (code == 10) continue;
                    if (code > 2) throw new InvalidDataException("bad frame");
                    if (code != 0) { message.SetLength(0); compressed = deflated; }
                    message.Write(data, 0, data.Length);
                    if (!last) continue;
                    byte[] all = message.ToArray();
                    message.SetLength(0);
                    if (compressed)
                    {
                        if (_inflater == null) throw new InvalidDataException("compressed message without compression");
                        all = _inflater.Message(all);
                    }
                    Received(Encoding.UTF8.GetString(all));
                }
            }
            catch (InvalidDataException e) { _broken = true; Problem = reason = e.Message; Error(e); }
            catch (Exception e) { reason = e.Message; }     // the connection stopped
            Closed(reason);
        }

        private byte[] Read(int count)
        {
            var data = new byte[count];
            for (int done = 0; done < count; )
            {
                int n = _stream.Read(data, done, count - done);
                if (n <= 0) throw new IOException("the server is not there");
                done += n;
            }
            return data;
        }

        private void Received(string json)
        {
            try
            {
                var packets = JsonConvert.DeserializeObject<List<ArchipelagoPacketBase>>(json, Converter);
                if (packets == null || PacketReceived == null) return;
                foreach (ArchipelagoPacketBase packet in packets) PacketReceived(packet);
            }
            catch (Exception e) { Error(e); }
        }

        // ------------------------------------------------------------ send

        // What the mod sends is very short, so it is not compressed. The standard allows it for each message.
        private void Write(int code, byte[] data)
        {
            var frame = new MemoryStream();
            frame.WriteByte((byte)(0x80 | code));
            if (data.Length < 126) frame.WriteByte((byte)(0x80 | data.Length));
            else if (data.Length < 65536) { frame.WriteByte(0x80 | 126); frame.WriteByte((byte)(data.Length >> 8)); frame.WriteByte((byte)data.Length); }
            else { frame.WriteByte(0x80 | 127); for (int i = 56; i >= 0; i -= 8) frame.WriteByte((byte)((long)data.Length >> i)); }
            var mask = new byte[4];
            lock (_writeLock)
            {
                _random.GetBytes(mask);
                frame.Write(mask, 0, 4);
                for (int i = 0; i < data.Length; i++) frame.WriteByte((byte)(data[i] ^ mask[i & 3]));
                _stream.Write(frame.GetBuffer(), 0, (int)frame.Length);
                _stream.Flush();
            }
        }

        public void SendPacket(ArchipelagoPacketBase packet) { SendMultiplePackets(packet); }
        public void SendMultiplePackets(List<ArchipelagoPacketBase> packets) { SendMultiplePackets(packets.ToArray()); }
        public void SendMultiplePackets(params ArchipelagoPacketBase[] packets)
        {
            if (!_open) throw new Archipelago.MultiClient.Net.Exceptions.ArchipelagoSocketClosedException();
            Write(1, Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(packets)));
            if (PacketsSent != null) try { PacketsSent(packets); } catch (Exception e) { Error(e); }
        }

        public Task SendPacketAsync(ArchipelagoPacketBase packet) { return SendMultiplePacketsAsync(packet); }
        public Task SendMultiplePacketsAsync(List<ArchipelagoPacketBase> packets) { return SendMultiplePacketsAsync(packets.ToArray()); }
        public Task SendMultiplePacketsAsync(params ArchipelagoPacketBase[] packets)
        {
            var done = new TaskCompletionSource<bool>();
            try { SendMultiplePackets(packets); done.SetResult(true); }
            catch (Exception e) { done.SetException(e); }
            return done.Task;
        }

        // ------------------------------------------------------------ end

        public Task DisconnectAsync()
        {
            return Task.Run(() =>
            {
                if (_open) try { Write(8, new byte[] { 3, 232 }); } catch (Exception) { }   // 1000: normal end
                Closed("");
            });
        }

        private void Closed(string reason)
        {
            _open = false;
            if (Interlocked.Exchange(ref _closed, 1) != 0) return;
            Drop();
            if (SocketClosed != null) try { SocketClosed(reason); } catch (Exception e) { Error(e); }
        }

        private void Drop()
        {
            try { if (_stream != null) _stream.Dispose(); } catch (Exception) { }
            try { if (_tcp != null) _tcp.Close(); } catch (Exception) { }
        }

        private void Error(Exception e) { if (ErrorReceived != null) try { ErrorReceived(e, e.Message); } catch (Exception) { } }

        // ------------------------------------------------------------ session

        /// <summary>The same session as ArchipelagoSessionFactory.CreateSession, with this socket. The constructors of the library are internal.</summary>
        public ArchipelagoSession CreateSession()
        {
            var parts = new List<object> { this };
            foreach (string name in new[] { "DataPackage.DataPackageCache", "Helpers.ConnectionInfoHelper", "Helpers.PlayerHelper", "DataPackage.ItemInfoResolver", "Helpers.LocationCheckHelper",
                "Helpers.ReceivedItemsHelper", "Helpers.RoomStateHelper", "Helpers.DataStorageHelper", "Helpers.MessageLogHelper", "Helpers.HintsHelper", "ArchipelagoSession" })
            {
                Type type = typeof(ArchipelagoSession).Assembly.GetType("Archipelago.MultiClient.Net." + name, true);
                ConstructorInfo make = type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).OrderBy(c => c.GetParameters().Length).First();
                parts.Add(make.Invoke(make.GetParameters().Select(p => parts.First(o => p.ParameterType.IsInstanceOfType(o))).ToArray()));
            }
            return (ArchipelagoSession)parts.Last();
        }
    }

    /// <summary>Decompresses raw deflate data (RFC 1951). The window stays from one message to the next.
    /// Written here because the DeflateStream of Mono needs a native library.</summary>
    public sealed class Inflater
    {
        private const int Window = 32768, MaxOutput = 256 * 1024 * 1024;
        private static readonly int[] LengthBase = { 3, 4, 5, 6, 7, 8, 9, 10, 11, 13, 15, 17, 19, 23, 27, 31, 35, 43, 51, 59, 67, 83, 99, 115, 131, 163, 195, 227, 258 };
        private static readonly int[] LengthBits = { 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5, 0 };
        private static readonly int[] FarBase = { 1, 2, 3, 4, 5, 7, 9, 13, 17, 25, 33, 49, 65, 97, 129, 193, 257, 385, 513, 769, 1025, 1537, 2049, 3073, 4097, 6145, 8193, 12289, 16385, 24577 };
        private static readonly int[] FarBits = { 0, 0, 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11, 12, 12, 13, 13 };
        private static readonly int[] Order = { 16, 17, 18, 0, 8, 7, 9, 6, 10, 5, 11, 4, 12, 3, 13, 2, 14, 1, 15 };
        private static readonly Codes FixedLengths = new Codes(Enumerable.Range(0, 288).Select(i => i < 144 ? 8 : i < 256 ? 9 : i < 280 ? 7 : 8).ToArray());
        private static readonly Codes FixedFar = new Codes(Enumerable.Repeat(5, 30).ToArray());

        private byte[] _out = new byte[Window * 4], _in;
        private int _end, _at, _bits, _bitCount;

        private sealed class Codes
        {
            public readonly int[] Count = new int[16], Symbols;
            public Codes(int[] lengths)
            {
                foreach (int n in lengths) Count[n]++;
                Count[0] = 0;
                Symbols = Enumerable.Range(0, lengths.Length).Where(i => lengths[i] > 0).OrderBy(i => lengths[i]).ToArray();    // OrderBy is stable
            }
        }

        /// <summary>One message, without the 00 00 FF FF at its end (RFC 7692, 7.2.2).</summary>
        public byte[] Message(byte[] data)
        {
            int keep = Math.Min(Window, _end);
            Buffer.BlockCopy(_out, _end - keep, _out, 0, keep);
            _end = keep;
            _in = new byte[data.Length + 4];
            Buffer.BlockCopy(data, 0, _in, 0, data.Length);
            _in[data.Length + 2] = _in[data.Length + 3] = 255;
            _at = _bits = _bitCount = 0;
            while (_at < _in.Length)
            {
                bool final = Bits(1) == 1;
                int kind = Bits(2);
                if (kind == 0) Stored();
                else if (kind == 1) Block(FixedLengths, FixedFar);
                else if (kind == 2) Dynamic();
                else throw new InvalidDataException("bad compressed data");
                if (final) break;
            }
            var result = new byte[_end - keep];
            Buffer.BlockCopy(_out, keep, result, 0, result.Length);
            return result;
        }

        private int Bits(int count)
        {
            while (_bitCount < count)
            {
                if (_at >= _in.Length) throw new InvalidDataException("the compressed data is too short");
                _bits |= _in[_at++] << _bitCount;
                _bitCount += 8;
            }
            int value = _bits & (1 << count) - 1;
            _bits >>= count;
            _bitCount -= count;
            return value;
        }

        private int Symbol(Codes codes)
        {
            int code = 0, first = 0, index = 0;
            for (int length = 1; length < 16; length++)
            {
                code |= Bits(1);
                int count = codes.Count[length];
                if (code - first < count) return codes.Symbols[index + code - first];
                index += count;
                first = first + count << 1;
                code <<= 1;
            }
            throw new InvalidDataException("bad compressed data");
        }

        private void Room(int more)
        {
            if (_end + more <= _out.Length) return;
            if (_end + more > MaxOutput) throw new InvalidDataException("the message is too long");
            Array.Resize(ref _out, Math.Max(_end + more, _out.Length * 2));
        }

        private void Stored()
        {
            _bits = _bitCount = 0;      // the block starts at the next byte
            int length = Bits(16), check = Bits(16);
            if ((length ^ check) != 0xFFFF || _at + length > _in.Length) throw new InvalidDataException("bad compressed data");
            Room(length);
            Buffer.BlockCopy(_in, _at, _out, _end, length);
            _at += length;
            _end += length;
        }

        private void Dynamic()
        {
            int lengths = Bits(5) + 257, fars = Bits(5) + 1, count = Bits(4) + 4;
            var sizes = new int[19];
            for (int i = 0; i < count; i++) sizes[Order[i]] = Bits(3);
            var codes = new Codes(sizes);
            var all = new int[lengths + fars];
            for (int i = 0; i < all.Length; )
            {
                int symbol = Symbol(codes);
                if (symbol < 16) { all[i++] = symbol; continue; }
                if (symbol == 16 && i == 0) throw new InvalidDataException("bad compressed data");
                int value = symbol == 16 ? all[i - 1] : 0, repeat = symbol == 16 ? 3 + Bits(2) : symbol == 17 ? 3 + Bits(3) : 11 + Bits(7);
                if (i + repeat > all.Length) throw new InvalidDataException("bad compressed data");
                while (repeat-- > 0) all[i++] = value;
            }
            Block(new Codes(all.Take(lengths).ToArray()), new Codes(all.Skip(lengths).ToArray()));
        }

        private void Block(Codes lengths, Codes fars)
        {
            while (true)
            {
                int symbol = Symbol(lengths);
                if (symbol == 256) return;
                if (symbol < 256) { Room(1); _out[_end++] = (byte)symbol; continue; }
                symbol -= 257;
                if (symbol >= LengthBase.Length) throw new InvalidDataException("bad compressed data");
                int length = LengthBase[symbol] + Bits(LengthBits[symbol]), far = Symbol(fars);
                if (far >= FarBase.Length) throw new InvalidDataException("bad compressed data");
                int distance = FarBase[far] + Bits(FarBits[far]);
                if (distance > _end) throw new InvalidDataException("bad compressed data");
                Room(length);
                for (; length > 0; length--, _end++) _out[_end] = _out[_end - distance];
            }
        }
    }
}
