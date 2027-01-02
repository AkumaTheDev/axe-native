using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

// The line to the server: a WebSocket with nothing held back. What is written goes out at once (Unity's own client lets the phone gather small
// messages first), reading and writing are done on threads of their own, and of states that wait only the newest is kept.
public class Line
{
    public enum Is { Opening, Open, Shut }
    public Is Now { get; private set; } = Is.Opening;
    // why it shut: the server's own number, 0 when the line broke
    public int Why { get; private set; }
    public string Trouble { get; private set; }
    // what came: whole messages, words or bytes
    public struct Said { public bool words; public byte[] b; public double at; }
    // one clock for every thread (s)
    public static double Clock => System.Diagnostics.Stopwatch.GetTimestamp() / (double)System.Diagnostics.Stopwatch.Frequency;
    public readonly ConcurrentQueue<Said> came = new ConcurrentQueue<Said>();

    readonly string host, path;
    readonly int port;
    readonly bool safe;
    readonly ConcurrentQueue<byte[]> out_ = new ConcurrentQueue<byte[]>();
    readonly AutoResetEvent wake = new AutoResetEvent(false);
    byte[] newest;
    TcpClient tcp;
    Stream s;
    volatile bool over;

    public Line(string host, int port, bool safe, string path)
    {
        this.host = host; this.port = port; this.safe = safe; this.path = path;
        new Thread(Reads) { IsBackground = true, Name = "line in" }.Start();
    }

    public void Shut() { over = true; Now = Is.Shut; wake.Set(); try { tcp?.Close(); } catch (Exception) { } }
    // a state: one that has not gone out yet is dropped for it
    public void State(byte[] b, int n) { Interlocked.Exchange(ref newest, Frame(2, b, n)); wake.Set(); }
    public void Bytes(byte[] b, int n) { out_.Enqueue(Frame(2, b, n)); wake.Set(); }
    public void Words(string w) { var b = Encoding.UTF8.GetBytes(w); out_.Enqueue(Frame(1, b, b.Length)); wake.Set(); }

    // (each thread has its own; the mask only has to be there)
    [ThreadStatic] static Random dice;
    static byte[] Frame(int kind, byte[] b, int n)
    {
        dice ??= new Random();
        int head = n < 126 ? 2 : 4;
        var f = new byte[head + 4 + n];
        f[0] = (byte)(0x80 | kind);
        if (n < 126) f[1] = (byte)(0x80 | n); else { f[1] = 0x80 | 126; f[2] = (byte)(n >> 8); f[3] = (byte)n; }
        for (int i = 0; i < 4; i++) f[head + i] = (byte)dice.Next(256);
        for (int i = 0; i < n; i++) f[head + 4 + i] = (byte)(b[i] ^ f[head + (i & 3)]);
        return f;
    }

    void Reads()
    {
        try
        {
            tcp = new TcpClient { NoDelay = true, SendTimeout = 8000, ReceiveTimeout = 20000 };
            var at = tcp.BeginConnect(host, port, null, null);
            if (!at.AsyncWaitHandle.WaitOne(8000)) throw new IOException("no answer");
            tcp.EndConnect(at);
            s = tcp.GetStream();
            if (safe) { var t = new SslStream(s, false); t.AuthenticateAsClient(host); s = t; }
            s = new Both(s);
            var key = new byte[16];
            using (var r = RandomNumberGenerator.Create()) r.GetBytes(key);
            string k = Convert.ToBase64String(key);
            var hello = Encoding.ASCII.GetBytes($"GET {path} HTTP/1.1\r\nHost: {host}{(port == 443 || port == 80 ? "" : ":" + port)}\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Key: {k}\r\nSec-WebSocket-Version: 13\r\n\r\n");
            s.Write(hello, 0, hello.Length); s.Flush();
            string first = Row(), row, good = null;
            while ((row = Row()).Length > 0) if (row.StartsWith("Sec-WebSocket-Accept:", StringComparison.OrdinalIgnoreCase)) good = row.Substring(21).Trim();
            var bits = first.Split(' ');
            if (bits.Length < 2 || bits[1] != "101") { Why = bits.Length > 1 && int.TryParse(bits[1], out int no) ? no : 0; throw new IOException("turned away: " + first); }
            using (var sha = SHA1.Create()) if (good != Convert.ToBase64String(sha.ComputeHash(Encoding.ASCII.GetBytes(k + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")))) throw new IOException("not a websocket");
            if (over) return;
            Now = Is.Open;
            new Thread(Writes) { IsBackground = true, Name = "line out" }.Start();
            Listen();
        }
        catch (Exception e) { if (!over) Trouble = e.GetType().Name + ": " + e.Message; }
        Shut();
    }

    // one row of the server's first answer
    string Row()
    {
        var r = new StringBuilder();
        for (int i = 0; i < 4096; i++) { int c = s.ReadByte(); if (c < 0) throw new EndOfStreamException(); if (c == '\n') return r.ToString().TrimEnd('\r'); r.Append((char)c); }
        throw new IOException("too long an answer");
    }
    void All(byte[] b, int n) { for (int i = 0; i < n;) { int k = s.Read(b, i, n - i); if (k <= 0) throw new EndOfStreamException(); i += k; } }

    void Listen()
    {
        var h = new byte[8];
        MemoryStream whole = null;
        bool words = false;
        while (!over)
        {
            All(h, 2);
            bool last = (h[0] & 0x80) != 0, masked = (h[1] & 0x80) != 0;
            int kind = h[0] & 15;
            long n = h[1] & 127;
            if (n == 126) { All(h, 2); n = h[0] << 8 | h[1]; }
            else if (n == 127) { All(h, 8); n = 0; for (int i = 0; i < 8; i++) n = n << 8 | h[i]; }
            if (masked || n < 0 || n > 1 << 20) throw new IOException("a message that cannot be");
            var b = new byte[n];
            All(b, (int)n);
            if (kind == 8) { if (n >= 2) Why = b[0] << 8 | b[1]; return; }
            if (kind == 9) { out_.Enqueue(Frame(10, b, (int)n)); wake.Set(); continue; }
            if (kind == 10) continue;
            if (kind != 0) { words = kind == 1; if (last) { came.Enqueue(new Said { words = words, b = b, at = Clock }); continue; } whole = new MemoryStream(); }
            if (whole == null || whole.Length + n > 1 << 20) throw new IOException("a piece of nothing");
            whole.Write(b, 0, (int)n);
            if (last) { came.Enqueue(new Said { words = words, b = whole.ToArray(), at = Clock }); whole = null; }
        }
    }

    const double Asks = 8;
    void Writes()
    {
        try
        {
            // (who is alone hears nothing from the server, and after twenty seconds of that the line was given up: so it is asked now and then)
            double asked = Clock;
            while (!over)
            {
                wake.WaitOne(1000);
                if (Clock - asked > Asks) { asked = Clock; var ask = Frame(9, new byte[0], 0); s.Write(ask, 0, ask.Length); }
                while (out_.TryDequeue(out var f)) s.Write(f, 0, f.Length);
                var now = Interlocked.Exchange(ref newest, null);
                if (now != null) s.Write(now, 0, now.Length);
                s.Flush();
            }
        }
        catch (Exception e) { if (!over) Trouble ??= e.GetType().Name + ": " + e.Message; Shut(); }
    }

    // reads a good piece at a time, so that a small message costs one call and not three
    class Both : Stream
    {
        readonly Stream s;
        readonly byte[] had = new byte[16384];
        int at, n;
        public Both(Stream s) { this.s = s; }
        public override int Read(byte[] b, int o, int k)
        {
            if (at == n) { at = 0; n = s.Read(had, 0, had.Length); if (n <= 0) { n = 0; return 0; } }
            int g = Math.Min(k, n - at);
            Buffer.BlockCopy(had, at, b, o, g);
            at += g;
            return g;
        }
        public override void Write(byte[] b, int o, int k) => s.Write(b, o, k);
        public override void Flush() => s.Flush();
        public override bool CanRead => true;
        public override bool CanWrite => true;
        public override bool CanSeek => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override long Seek(long o, SeekOrigin w) => throw new NotSupportedException();
        public override void SetLength(long v) => throw new NotSupportedException();
    }
}
