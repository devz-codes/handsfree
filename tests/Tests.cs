// Runs without Windows, keys or the internet: small stand-in servers play Claude and Gemini.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Handsfree
{
    class FakeDesktop : IDesktop
    {
        int frame; public int Released;
        public string Read() { return "Size 1536x864\nACTIVE WINDOW \"Untitled - Paint\" (mspaint)\n[1] button \"Pencil\" @100,80 30x30\n"; }
        public byte[] Screenshot() { return new byte[] { 1, 2, 3 }; }
        public string Do(Dictionary<string, object> s, CancellationToken ct) { if (Json.Str(s, "target") == "bad") throw new StepException("nope"); return null; }
        public void Release() { Released++; }
        public byte[] Frame(double[] region, int max, out byte[] thumb)
        {
            frame++; thumb = new byte[1296]; for (int i = 0; i < thumb.Length; i++) thumb[i] = (byte)(frame < 4 ? frame * 40 : 200);
            return new byte[] { (byte)frame };
        }
    }

    static class Tests
    {
        static int failed;
        static void Check(string what, bool ok) { if (!ok) failed++; Console.WriteLine((ok ? "PASS  " : "FAIL  ") + what); }
        static Dictionary<string, object> J(string s) { return Json.Read(s.Replace('\'', '"')); }

        // ---- stand-in Claude ----
        static readonly List<string> requests = new List<string>();
        static string ClaudeServer(Func<Dictionary<string, object>, KeyValuePair<int, object>> answer)
        {
            var l = new TcpListener(IPAddress.Loopback, 0); l.Start();
            new Thread(() => { while (true) { var c = l.AcceptTcpClient(); Task.Run(() =>
            {
                using (c) using (var s = c.GetStream())
                {
                    var head = Head(s); int len = 0; foreach (var line in head.Split('\n')) if (line.ToLowerInvariant().StartsWith("content-length:")) len = int.Parse(line.Substring(15).Trim());
                    if (head.ToLowerInvariant().Contains("100-continue")) { var g = Encoding.ASCII.GetBytes("HTTP/1.1 100 Continue\r\n\r\n"); s.Write(g, 0, g.Length); }
                    var body = Encoding.UTF8.GetString(Exactly(s, len)); lock (requests) requests.Add(head + body);
                    var r = answer(Json.Read(body)); var d = Encoding.UTF8.GetBytes(Json.Write(r.Value));
                    var h = Encoding.ASCII.GetBytes("HTTP/1.1 " + r.Key + " X\r\nContent-Type: application/json\r\nContent-Length: " + d.Length + "\r\nConnection: close\r\n\r\n");
                    try { s.Write(h, 0, h.Length); s.Write(d, 0, d.Length); } catch (IOException) { }
                }
            }); } }) { IsBackground = true }.Start();
            return "http://127.0.0.1:" + ((IPEndPoint)l.LocalEndpoint).Port + "/";
        }
        static string Head(Stream s) { var b = new StringBuilder(); int c; while ((c = s.ReadByte()) >= 0) { b.Append((char)c); if (c == '\n' && b.ToString().EndsWith("\r\n\r\n")) break; } return b.ToString(); }
        static byte[] Exactly(Stream s, int n) { var b = new byte[n]; int g = 0; while (g < n) { int r = s.Read(b, g, n - g); if (r <= 0) throw new IOException("closed"); g += r; } return b; }
        static KeyValuePair<int, object> Ok(string stop, params object[] content)
        {
            return new KeyValuePair<int, object>(200, Json.Obj("content", content, "stop_reason", stop, "usage", Json.Obj("input_tokens", 1000, "output_tokens", 200, "cache_creation_input_tokens", 2000, "cache_read_input_tokens", 1000)));
        }
        static object Say(string t) { return Json.Obj("type", "text", "text", t); }
        static object Use(string id, string name, string input) { return Json.Obj("type", "tool_use", "id", id, "name", name, "input", J(input)); }

        static KeyValuePair<int, object> Claude(Dictionary<string, object> body)
        {
            var all = Json.Write(body); int n = 0; object last = null; foreach (var m in Json.List(body, "messages")) { n++; last = m; }
            if (all.Contains("GOAL:")) return Ok("end_turn", Say("Here:\n{\"notes\":\"counted\",\"items\":[{\"id\":\"score\",\"text\":\"1 - 0\"}],\"say\":\"\",\"done\":false}"));
            if (all.Contains("BADKEY")) return new KeyValuePair<int, object>(401, Json.Obj("error", Json.Obj("message", "invalid x-api-key")));
            if (all.Contains("SLOW")) { Thread.Sleep(3000); return Ok("end_turn", Say("late")); }
            if (all.Contains("MIDTASK"))
            {
                if (n == 1) { Thread.Sleep(700); return Ok("tool_use", Use("z", "overlay", "{'items':[]}")); }
                return Ok("end_turn", Say(Json.Write(last).Contains("make it red") ? "added seen" : "not seen"));
            }
            if (n == 1) return Ok("tool_use", Json.Obj("type", "thinking", "thinking", "", "signature", "s+/<>="), Use("a", "act", "{'steps':[{'do':'open','target':'paint'},{'do':'circle','x':700.5,'y':400,'r':90}]}"));
            if (n == 3) return Ok("tool_use", Use("b", "act", "{'steps':[{'do':'open','target':'bad'},{'do':'wait'}]}"), Use("c", "screenshot", "{}"));
            return Ok("end_turn", Say("Done."));
        }

        // ---- stand-in Gemini: one connection, just enough WebSocket ----
        static string GeminiServer(List<string> seen)
        {
            var l = new TcpListener(IPAddress.Loopback, 0); l.Start();
            Task.Run(() =>
            {
                using (var c = l.AcceptTcpClient()) using (var s = c.GetStream())
                {
                    var head = Head(s); string key = ""; foreach (var line in head.Split('\n')) if (line.ToLowerInvariant().StartsWith("sec-websocket-key:")) key = line.Substring(18).Trim();
                    string accept; using (var sha = SHA1.Create()) accept = Convert.ToBase64String(sha.ComputeHash(Encoding.ASCII.GetBytes(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
                    var hs = Encoding.ASCII.GetBytes("HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: " + accept + "\r\n\r\n"); s.Write(hs, 0, hs.Length);
                    var sound = Convert.ToBase64String(new byte[4800]); int audio = 0;
                    try
                    {
                        while (true)
                        {
                            var h = Exactly(s, 2); if ((h[0] & 15) == 8) return; int len = h[1] & 127;
                            if (len == 126) { var e = Exactly(s, 2); len = e[0] << 8 | e[1]; } else if (len == 127) { var e = Exactly(s, 8); len = e[4] << 24 | e[5] << 16 | e[6] << 8 | e[7]; }
                            var mask = Exactly(s, 4); var d = Exactly(s, len); for (int i = 0; i < len; i++) d[i] ^= mask[i % 4];
                            if ((h[0] & 15) != 1) continue;
                            var t = Encoding.UTF8.GetString(d);
                            if (t.StartsWith("{\"setup\"")) { lock (seen) seen.Add(t); Frame(s, "{\"setupComplete\":{}}"); }
                            else if (t.Contains("\"audio\""))
                            {
                                if (++audio == 3) { Frame(s, "{\"serverContent\":{\"inputTranscription\":{\"text\":\"Open Paint\"}}}"); Frame(s, "{\"toolCall\":{\"functionCalls\":[{\"id\":\"1\",\"name\":\"do_task\",\"args\":{\"task\":\"open paint\"}}]}}"); }
                                if (audio == 5) Frame(s, "{\"serverContent\":{\"modelTurn\":{\"parts\":[{\"inlineData\":{\"data\":\"" + sound + "\"}}]},\"outputTranscription\":{\"text\":\"On it, I will\"},\"turnComplete\":true}}");
                            }
                            else { lock (seen) seen.Add(t); if (t.Contains("SAY:")) Frame(s, "{\"serverContent\":{\"modelTurn\":{\"parts\":[{\"inlineData\":{\"data\":\"" + sound + "\"}}]},\"outputTranscription\":{\"text\":\"Done.\"},\"turnComplete\":true}}"); }
                        }
                    }
                    catch (IOException) { }
                }
            });
            return "ws://127.0.0.1:" + ((IPEndPoint)l.LocalEndpoint).Port + "/";
        }
        static void Frame(Stream s, string t)
        {
            var d = Encoding.UTF8.GetBytes(t); var h = d.Length < 126 ? new byte[] { 0x81, (byte)d.Length } : new byte[] { 0x81, 126, (byte)(d.Length >> 8), (byte)d.Length };
            s.Write(h, 0, h.Length); s.Write(d, 0, d.Length);
        }

        static int Main()
        {
            var no = CancellationToken.None; var cfg = new Settings { ClaudeKey = "claude-key", GeminiKey = "gemini-key" }; var desk = new FakeDesktop();
            var agent = new ClaudeAgent(cfg, desk) { Url = ClaudeServer(Claude) }; double cost = 0; int calls = 0; agent.OnCost = c => { cost += c; Interlocked.Increment(ref calls); };

            Console.WriteLine("Claude");
            Check("a task runs to its answer", agent.Run("draw", no).Result == "Done.");
            Check("three calls cost $0.0273", Math.Abs(cost - 0.0273) < 1e-6);
            Check("held keys are released", desk.Released == 1);
            lock (requests)
            {
                Check("the key is sent as a header only", requests[0].Contains("claude-key") && !requests[0].Substring(requests[0].IndexOf("\r\n\r\n")).Contains("claude-key"));
                Check("Claude's own blocks go back unchanged", Json.Str(new List<object>(Json.List(new List<object>(Json.List(Json.Read(requests[1].Substring(requests[1].IndexOf("\r\n\r\n") + 4)), "messages"))[1], "content"))[0], "signature") == "s+/<>=");
                Check("a failed step is reported", requests[2].Contains("Step 1 failed: nope"));
            }
            var stop = new CancellationTokenSource(); var slow = agent.Run("SLOW", stop.Token); Thread.Sleep(300); stop.Cancel(); bool stopped = false;
            try { slow.Wait(); } catch (AggregateException e) { stopped = e.InnerException is OperationCanceledException; }
            Check("Stop works while Claude is thinking", stopped);
            string msg = ""; try { agent.Run("BADKEY", no).Wait(); } catch (AggregateException e) { msg = e.InnerException.Message; }
            Check("a bad key gets a clear message", msg.Contains("Check it in Settings"));
            agent.Extra = (t, i, c) => "ok"; var mid = agent.Run("MIDTASK", no); Thread.Sleep(250); agent.Add("make it red");
            Check("words added mid-task reach Claude", mid.Result == "added seen");

            Console.WriteLine("Overlay and watching");
            var o = new Overlay();
            o.Apply(J("{'items':[{'id':'score','text':'0 - 0','x':768,'y':60,'size':64},{'id':'c','kind':'circle','x':300,'y':500,'r':70,'color':'red'},{'id':'a','kind':'arrow','x':700,'y':700,'x2':400,'y2':540}]}"), new Rectangle(0, 0, 1920, 1080), 0.8);
            using (var b = new Bitmap(1920, 1080, PixelFormat.Format32bppPArgb))
            {
                Thread.Sleep(450); bool moving; using (var g = Graphics.FromImage(b)) moving = o.Render(g);
                Check("items are drawn at the right place", b.GetPixel(375 + 87, 625).R > 200 && b.GetPixel(5, 5).A == 0); Check("drawing settles", !moving);
            }
            Check("unknown items are refused", !o.Update(J("{'id':'zz','text':'1'}")));
            bool badColour = false; try { o.Apply(J("{'items':[{'id':'q','color':'nocolour'}]}"), Rectangle.Empty, 1); } catch (StepException) { badColour = true; } Check("bad colours are refused", badColour);
            var w = new Watcher(agent, new FakeDesktop(), o); w.Tool(J("{'op':'start','goal':'keep score'}")); Thread.Sleep(3500); int before = calls; Thread.Sleep(1200);
            Check("the watcher updates the score", o.Describe().Contains("\"1 - 0\"")); Check("nothing is spent while the screen is still", w.Running && calls == before); w.Stop();

            Console.WriteLine("Panels");
            var dir = Path.Combine(Path.GetTempPath(), "handsfree-tests-" + Guid.NewGuid().ToString("N")); var p = new Panels(dir); string url = null; var http = new HttpClient();
            p.ShowWindow = (u, t, a, b, c) => { url = u; Task.Run(() => Page(http, u)); };
            var r = p.Tool(J("{'op':'open','name':'Rock Paper Scissors'}"), no);
            Check("a panel opens and lists its actions", r.StartsWith("Panel is open") && r.Contains("play (a move)"));
            Check("the voice can use an action", p.Action(null, "play", "rock") == "played rock");
            var html = http.GetAsync(url).Result;
            Check("pages cannot load anything from outside", string.Join("", html.Headers.GetValues("Content-Security-Policy")).Contains("default-src 'none'"));
            Check("a wrong secret is refused", http.GetAsync(System.Text.RegularExpressions.Regex.Replace(url, "/[^/]+/p/", "/wrong/p/")).Result.StatusCode == HttpStatusCode.NotFound);
            var other = new HttpRequestMessage(HttpMethod.Get, url); other.Headers.Host = "evil.example"; Check("other host names are refused", http.SendAsync(other).Result.StatusCode == HttpStatusCode.NotFound);

            Console.WriteLine("Voice");
            var seen = new List<string>(); var v = new GeminiVoice(cfg) { Url = GeminiServer(seen) }; int sound = 0; string heard = "", spoke = "", did = "";
            v.OnHeard = t => heard += t; v.OnSpoke = t => spoke += t; v.OnAudio = d => sound += d.Length; v.OnCall = (n, a) => { did = n + ":" + Json.Str(a, "task"); Task.Delay(500).ContinueWith(_ => v.Tell("SAY: Done.")); return "Started."; };
            var end = new CancellationTokenSource(); var run = v.Run(end.Token); for (int i = 0; i < 40; i++) { v.SendAudio(new byte[1600]); Thread.Sleep(50); }
            Check("speech becomes a task", heard == "Open Paint" && did == "do_task:open paint"); Check("the handover is silent and the result is spoken", sound == 4800 && spoke == "Done.");
            end.Cancel(); Check("listening ends cleanly", run.Wait(3000));

            Console.WriteLine("Input");
            Check("key names", string.Join(",", WindowsDesktop.ParseKeys("ctrl+shift+t")) == "17,16,84" && WindowsDesktop.ParseKeys("F5")[0] == 0x74);
            bool exact = true; foreach (var size in new[] { 1366, 1920, 2560, 3840, 5760 }) for (int x = 0; x < size; x++) if (WindowsDesktop.Abs(x, size) * (long)size / 65536 != x) exact = false;
            Check("mouse positions are exact to the pixel", exact);

            Console.WriteLine(failed == 0 ? "\nAll tests passed." : "\n" + failed + " failed."); Environment.Exit(failed == 0 ? 0 : 1); return 0;
        }

        /// <summary>Does what bridge.js does in a real panel.</summary>
        static async Task Page(HttpClient http, string url)
        {
            await http.GetStringAsync(url); Func<string, string, Task<string>> post = async (k, b) => await (await http.PostAsync(url.Replace("/p/", "/" + k + "/"), new StringContent(b))).Content.ReadAsStringAsync();
            await post("hello", "play (a move)");
            while (true) { var t = await post("poll", ""); if (t.Length > 0) { var m = Json.Read(t); await post("reply", Json.Write(Json.Obj("cid", Json.Str(m, "cid"), "result", "played " + Json.Str(m, "value")))); } }
        }
    }
}
