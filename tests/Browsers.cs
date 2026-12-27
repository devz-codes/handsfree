// The real app doing two tasks in real Chrome and Edge on a Windows desktop.
// Only Claude's replies are scripted, by a small stand-in server. It also saves the pictures used in the README.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Handsfree
{
    static class Browsers
    {
        static int failed; static string site, list = ""; static volatile string searched = "", clicked = ""; static int stage, bx, by;
        static void Check(string what, bool ok) { if (!ok) failed++; Console.WriteLine((ok ? "PASS  " : "FAIL  ") + what); }

        const string Style = "<!doctype html><meta charset=utf-8><style>body{margin:0;font:17px 'Segoe UI',sans-serif;color:#1c2421;background:#f3f6f4}header{background:#0e6e56;color:#fff;padding:18px 36px;font-size:22px;font-weight:600}main{max-width:640px;padding:28px 36px}h1{font-size:28px;margin:0 0 18px}form{display:flex;gap:12px;align-items:end}label{display:grid;gap:4px;font-size:14px;color:#5c6963}input{font:inherit;font-size:18px;padding:10px;width:170px;border:1px solid #b9c5bf;border-radius:8px}button,.b{font:inherit;font-weight:600;padding:12px 20px;border:0;border-radius:8px;background:#0e6e56;color:#fff}.r{display:flex;justify-content:space-between;background:#fff;border:1px solid #d6dcd8;border-radius:10px;padding:16px 20px;margin-top:12px}.r b{font-size:20px}</style>";
        static string Page(string path)
        {
            if (path.StartsWith("/orders")) { if (path.Contains("done")) clicked = "yes"; return Style + "<title>Orders</title><header>Paper & Pen</header><main><h1>Order 20418</h1><div class=r><span>Notebook, A5</span><b>₹420</b></div><div class=r><span>Fountain pen</span><b>₹1,150</b></div><div class=r><span>Total paid</span><b>₹1,570</b></div><p style='display:flex;gap:12px;margin-top:24px'><button style='background:#5c6963'>Track order</button><button onclick=\"location='/orders?done'\">Download invoice</button></p></main>"; }
            var q = Regex.Match(path, "from=([^&]*)&to=([^&]*)"); var rows = "";
            if (q.Success) { searched = q.Groups[1].Value + ">" + q.Groups[2].Value; foreach (var f in new[] { "07:10|₹3,450", "11:45|₹3,980", "18:20|₹4,210" }) rows += "<div class=r><b>" + f.Split('|')[0] + "</b><span>" + q.Groups[1].Value + " to " + q.Groups[2].Value + ", direct</span><b>" + f.Split('|')[1] + "</b></div>"; }
            return Style + "<title>Trip finder</title><header>Trip finder</header><main><h1>Find a flight</h1><form><label>From<input name=from autocomplete=off value='" + (q.Success ? q.Groups[1].Value : "") + "'></label><label>To<input name=to autocomplete=off value='" + (q.Success ? q.Groups[2].Value : "") + "'></label><button>Search flights</button></form>" + rows + "</main>";
        }

        static int Serve(Func<string, string, string> answer, string type, int port)
        {
            var l = new TcpListener(IPAddress.Loopback, port); l.Start();
            new Thread(() => { while (true) { var c = l.AcceptTcpClient(); System.Threading.Tasks.Task.Run(() => { try { using (c) using (var s = c.GetStream())
            {
                s.ReadTimeout = 20000; var h = new StringBuilder(); int b; while ((b = s.ReadByte()) >= 0) { h.Append((char)b); if (b == '\n' && h.ToString().EndsWith("\r\n\r\n")) break; }
                var head = h.ToString(); if (head.Length == 0) return; var m = Regex.Match(head, "(?i)content-length: *(\\d+)"); var body = new byte[m.Success ? int.Parse(m.Groups[1].Value) : 0];
                if (head.Contains("100-continue")) { var g = Encoding.ASCII.GetBytes("HTTP/1.1 100 Continue\r\n\r\n"); s.Write(g, 0, g.Length); }
                int n = 0; while (n < body.Length) { int r = s.Read(body, n, body.Length - n); if (r <= 0) return; n += r; }
                var d = Encoding.UTF8.GetBytes(answer(head.Split(' ')[1], Encoding.UTF8.GetString(body)));
                var o = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: " + type + "; charset=utf-8\r\nContent-Length: " + d.Length + "\r\nConnection: close\r\n\r\n"); s.Write(o, 0, o.Length); s.Write(d, 0, d.Length);
            } } catch (IOException) { } }); } }) { IsBackground = true }.Start();
            return ((IPEndPoint)l.LocalEndpoint).Port;
        }

        // ---- the stand-in for Claude: it finds things by name in the list the app sent, as Claude does ----
        static Match Find(string kind, string name)
        {
            var m = Regex.Match(list, @"\[(\d+)\] " + kind + " \"" + name + "[^\"]*\" @(\\d+),(\\d+) (\\d+)x(\\d+)"); if (!m.Success) throw new StepException("Not in the list: " + name); return m;
        }
        static string Reply(string path, string body)
        {
            object content; var msgs = new List<object>(Json.List(Json.Read(body), "messages"));
            var first = Json.Str(new List<object>(Json.List(msgs[0], "content"))[0], "text"); var last = new List<object>(Json.List(msgs[msgs.Count - 1], "content"))[0];
            list = Json.Str(last, "text") ?? Json.Str(last, "content") ?? list; bool edge = first.Contains("The user now says: In Edge");
            if (msgs.Count == 1) stage = 0;
            // A new browser may greet people first, sometimes a moment late. Move past it, then type the address again.
            var hello = Regex.Match(list, "\\[(\\d+)\\] button \"(Stay signed out|Don't sign in|Start without your data|Continue without signing in|Confirm and continue|Continue without this data)[^\"]*\"");
            if ((stage == 1 || stage == 2) && hello.Success) { stage = 1; return Wrap(Act("{\"steps\":[{\"do\":\"click\",\"id\":" + hello.Groups[1] + "},{\"do\":\"wait\",\"ms\":3000}]}")); }
            int turn = ++stage;
            try
            {
                if (turn == 1) content = Act("{\"steps\":[{\"do\":\"open\",\"target\":\"" + (edge ? "edge" : "chrome") + "\"},{\"do\":\"wait\",\"ms\":2500}]}");
                else if (turn == 2) content = Act("{\"steps\":[{\"do\":\"key\",\"keys\":\"ctrl+l\"},{\"do\":\"type\",\"text\":\"" + site + (edge ? "/orders" : "/flights") + "\",\"enter\":true},{\"do\":\"wait\",\"ms\":2500}]}");
                else if (turn == 3 && !edge) content = Act("{\"steps\":[{\"do\":\"type\",\"id\":" + Find("text field", "From").Groups[1] + ",\"text\":\"Mumbai\"},{\"do\":\"type\",\"id\":" + Find("text field", "To").Groups[1] + ",\"text\":\"Goa\"},{\"do\":\"click\",\"id\":" + Find("button", "Search flights").Groups[1] + "},{\"do\":\"wait\",\"ms\":1500}]}");
                else if (turn == 3)
                {
                    var b = Find("button", "Download invoice"); int x = int.Parse(b.Groups[2].Value), y = int.Parse(b.Groups[3].Value), w = int.Parse(b.Groups[4].Value) + 20, h = int.Parse(b.Groups[5].Value) + 20; bx = x; by = y;
                    content = Json.Obj("type", "tool_use", "id", "t3", "name", "overlay", "input", Json.Read("{\"items\":[{\"id\":\"frame\",\"kind\":\"box\",\"x\":" + (x - w / 2) + ",\"y\":" + (y - h / 2) + ",\"w\":" + w + ",\"h\":" + h + ",\"color\":\"#ff8a00\",\"thick\":5},{\"id\":\"arrow\",\"kind\":\"arrow\",\"x\":" + (x + 190) + ",\"y\":" + (y + 110) + ",\"x2\":" + (x + 40) + ",\"y2\":" + (y + h / 2 + 10) + ",\"color\":\"#ff8a00\",\"thick\":5},{\"id\":\"note\",\"text\":\"Click here for your invoice\",\"x\":" + (x + 190) + ",\"y\":" + (y + 135) + ",\"size\":24}]}"));
                }
                else content = Json.Obj("type", "text", "text", edge ? "It is the marked button." : "The cheapest is the 07:10, for ₹3,450.");
            }
            catch (StepException e) { failed++; Console.WriteLine("FAIL  " + e.Message + "\n" + list); content = Json.Obj("type", "text", "text", "Could not finish."); }
            return Wrap(content);
        }
        static string Wrap(object content)
        {
            return Json.Write(Json.Obj("content", new[] { content }, "stop_reason", "end_turn", "usage", Json.Obj("input_tokens", 9000, "output_tokens", 500)));
        }
        static object Act(string input) { return Json.Obj("type", "tool_use", "id", "t", "name", "act", "input", Json.Read(input)); }

        static T Inside<T>(Control c, Predicate<T> p) where T : Control { foreach (Control k in c.Controls) { var t = k as T; if (t != null && p(t)) return t; } return null; }

        [STAThread]
        static int Main()
        {
            Native.SetProcessDpiAwarenessContext((IntPtr)(-4)); Application.EnableVisualStyles();
            var keep = Settings.Load(); if (keep.ClaudeKey.Length > 0) { Console.WriteLine("This PC has Handsfree settings. Run this on a test PC."); return 1; }
            new Settings { ClaudeKey = "stand-in" }.Save();
            var name = Environment.GetEnvironmentVariable("HANDSFREE_SITE");   // a made-up name for the pictures, set up in the hosts file
            if (name != null) { Serve((p, b) => Page(p), "text/html", 80); site = "http://" + name; } else site = "http://127.0.0.1:" + Serve((p, b) => Page(p), "text/html", 0);
            var claude = "http://127.0.0.1:" + Serve(Reply, "application/json", 0) + "/";
            Native.EnumWindows((h, l) => { if (Native.IsWindowVisible(h) && Native.Title(h).Length > 0 && Native.Title(h) != "Program Manager") Native.ShowWindow(h, 6); return true; }, IntPtr.Zero);
            var desk = new WindowsDesktop(); var form = new MainForm(desk, claude, null); form.HandleCreated += delegate { form.AttachWindows(desk); };
            var work = new Thread(() =>
            {
                try
                {
                    Thread.Sleep(2500); form.Invoke((Action)(() => Native.SetWindowDisplayAffinity(form.Handle, 0)));   // show our window in the pictures
                    form.Invoke((Action)SettingsPicture);
                    Ask(form, "Open Chrome and find me a flight from Mumbai to Goa", "₹3,450."); File.WriteAllBytes("dist\\chrome.jpg", desk.Screenshot());
                    Check("Chrome: opens, fills in a form and searches", searched == "Mumbai>Goa"); Check("Chrome: the results can be read back", list.Contains("07:10"));
                    Ask(form, "In Edge, show me where to download my invoice", "marked button."); Thread.Sleep(700); File.WriteAllBytes("dist\\edge.jpg", desk.Screenshot());
                    desk.Do(Json.Obj("do", "click", "x", bx, "y", by), CancellationToken.None); Thread.Sleep(1500);
                    Check("Edge: a click goes through the drawing to the button", clicked == "yes");
                }
                catch (Exception e) { failed++; Console.WriteLine("FAIL  " + e); File.WriteAllBytes("dist\\browser-problem.jpg", desk.Screenshot()); }
                if (failed > 0) Console.WriteLine("Last list:\n" + list);
                form.BeginInvoke((Action)Application.ExitThread);
            }) { IsBackground = true };
            work.Start(); Application.Run(form); File.Delete(Path.Combine(Settings.Dir, "settings.json")); return failed == 0 ? 0 : 1;
        }
        // The Settings window as a new user would fill it in. The keys are made up and nothing is saved.
        static void SettingsPicture()
        {
            using (var f = new SettingsForm(new Settings { ClaudeKey = "made-up-claude-key-for-the-picture", GeminiKey = "made-up-gemini-key-for-picture" }))
            {
                f.Show(); f.ActiveControl = Inside<Button>(f, x => x.Text == "Save"); Application.DoEvents(); Thread.Sleep(600); Application.DoEvents();
                using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height)); b.Save("dist\\settings.jpg", System.Drawing.Imaging.ImageFormat.Jpeg); }
                f.Close();
            }
        }

        static void Ask(MainForm form, string ask, string ending)
        {
            form.Invoke((Action)(() => { Inside<TextBox>(form, t => true).Text = ask; Inside<Button>(form, x => x.Text == "Go").PerformClick(); }));
            for (int i = 0; i < 120; i++) { Thread.Sleep(500); var log = (string)form.Invoke((Func<string>)(() => Inside<RichTextBox>(form, t => true).Text)); if (log.Contains(ending) || log.Contains("Could not finish") || log.Contains("wrong:")) return; }
            throw new StepException("The task did not finish: " + ask);
        }
    }
}
