using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: AssemblyTitle("Handsfree")]
[assembly: AssemblyProduct("Handsfree")]
[assembly: AssemblyVersion("0.2.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace Handsfree
{
    static class Look
    {
        public static readonly Color Back = Color.FromArgb(247, 248, 246), Ink = Color.FromArgb(28, 36, 33), Soft = Color.FromArgb(98, 110, 105),
            Line = Color.FromArgb(214, 220, 216), Go = Color.FromArgb(14, 110, 86), Halt = Color.FromArgb(178, 52, 40);
        public static Font F(float size, bool bold = false) { return new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular); }
        public static Button Btn(string text, Color back, Color fore)
        {
            var b = new Button { Text = text, FlatStyle = FlatStyle.Flat, BackColor = back, ForeColor = fore, Font = F(10, true), Cursor = Cursors.Hand };
            b.FlatAppearance.BorderColor = back == Color.White ? Line : back;
            return b;
        }
    }

    class LevelBar : Control
    {
        double level;
        public LevelBar() { DoubleBuffered = true; }
        public void Set(double v) { level = Math.Min(1, v * 6); Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            using (var b = new SolidBrush(Look.Line)) e.Graphics.FillRectangle(b, ClientRectangle);
            using (var b = new SolidBrush(Look.Go)) e.Graphics.FillRectangle(b, 0, 0, (int)(Width * level), Height);
        }
    }

    class SettingsForm : Form
    {
        readonly TextBox claude, gemini, voice; readonly ComboBox model, watch;
        static readonly string[] Ids = { "claude-sonnet-5-6", "claude-opus-5-6", "claude-haiku-5-5" };
        static readonly string[] Names = { "Sonnet 5.6", "Opus 5.6 (stronger, double the price)", "Haiku 5.5 (quickest and cheapest)" };
        public SettingsForm(Settings s)
        {
            Text = "Handsfree settings"; Font = Look.F(9.5f); BackColor = Look.Back; ForeColor = Look.Ink;
            AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(420, 500); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterScreen; TopMost = true;
            int y = 18;
            claude = Box("Claude API key", s.ClaudeKey, true, ref y, "Needed. From platform.claude.com, under API keys.");
            gemini = Box("Gemini API key", s.GeminiKey, true, ref y, "For voice. Leave blank to type your requests instead.");
            model = Pick("Claude model for tasks", s.ClaudeModel, ref y); watch = Pick("Claude model for live watching", s.WatchModel, ref y);
            voice = Box("Gemini voice model", s.GeminiModel, false, ref y, null);
            var note = new Label { Text = "Keys are encrypted on this PC. While you use the app, details and pictures of your screen go to Anthropic (Claude), and your voice goes to Google (Gemini).", ForeColor = Look.Soft, Bounds = new Rectangle(20, 422, 270, 70), Font = Look.F(8.5f) }; Controls.Add(note);
            var ok = Look.Btn("Save", Look.Go, Color.White); ok.Bounds = new Rectangle(300, 450, 100, 34); Controls.Add(ok); AcceptButton = ok;
            ok.Click += delegate
            {
                if (claude.Text.Trim().Length == 0) { MessageBox.Show(this, "Please enter your Claude API key.", "Handsfree"); return; }
                s.ClaudeKey = claude.Text.Trim(); s.GeminiKey = gemini.Text.Trim(); s.ClaudeModel = Ids[model.SelectedIndex]; s.WatchModel = Ids[watch.SelectedIndex];
                s.GeminiModel = voice.Text.Trim().Length > 0 ? voice.Text.Trim() : "gemini-4-live";
                try { s.Save(); } catch (Exception e) { MessageBox.Show(this, "The settings could not be saved: " + e.Message, "Handsfree"); return; }
                DialogResult = DialogResult.OK;
            };
        }
        ComboBox Pick(string label, string value, ref int y)
        {
            Label(label, y); y += 22;
            var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Bounds = new Rectangle(20, y, 380, 28) };
            c.Items.AddRange(Names); c.SelectedIndex = Math.Max(0, Array.IndexOf(Ids, value)); Controls.Add(c); y += 44; return c;
        }
        void Label(string t, int y) { Controls.Add(new Label { Text = t, Font = Look.F(9.5f, true), Bounds = new Rectangle(20, y, 380, 20) }); }
        TextBox Box(string label, string value, bool secret, ref int y, string hint)
        {
            Label(label, y); y += 22;
            var b = new TextBox { Text = value, UseSystemPasswordChar = secret, Bounds = new Rectangle(20, y, 380, 26) }; Controls.Add(b); y += 29;
            if (hint != null) { Controls.Add(new Label { Text = hint, ForeColor = Look.Soft, Font = Look.F(8.5f), Bounds = new Rectangle(20, y, 380, 18) }); y += 28; }
            return b;
        }
    }

    public class MainForm : Form
    {
        readonly Settings cfg = Settings.Load(); readonly IDesktop desk; readonly ClaudeAgent agent;
        readonly Mic mic = new Mic(); readonly Speaker speaker = new Speaker(); GeminiVoice voice;
        readonly Label status, cost; readonly Button listen, stop; readonly LevelBar level; readonly RichTextBox log; readonly TextBox input;
        readonly Overlay overlay = new Overlay(); readonly Panels panels; readonly Watcher watcher; readonly List<string> talk = new List<string>();
        volatile string doing = "", lastResult = "nothing yet"; volatile string current = "";
        CancellationTokenSource work, live; volatile bool busy; double total, taskCost; int silent; DateTime lastLevel;
        Native.HookProc hook;   // kept so it is not collected

        public MainForm(IDesktop d, string claudeUrl, string geminiUrl)
        {
            desk = d; agent = new ClaudeAgent(cfg, d); if (claudeUrl != null) agent.Url = claudeUrl; this.geminiUrl = geminiUrl;
            panels = new Panels(System.IO.Path.Combine(Settings.Dir, "panels")); watcher = new Watcher(agent, d, overlay);
            agent.Extra = Extra; agent.Around = () => overlay.Describe() + watcher.Describe() + panels.Describe(true); agent.Heard = Talk;
            panels.OnSay = Say; watcher.OnSay = Say;
            panels.OnTask = t => Ui(() => { Line("Panel: " + t, Look.Ink, true); Begin(t); });
            panels.OnAsk = (q, image) =>
            {
                var c = new List<object>(); var m = System.Text.RegularExpressions.Regex.Match(image ?? "", "^data:(image/(?:jpeg|png|webp));base64,(.+)$");
                if (m.Success) c.Add(Json.Obj("type", "image", "source", Json.Obj("type", "base64", "media_type", m.Groups[1].Value, "data", m.Groups[2].Value)));
                c.Add(Json.Obj("type", "text", "text", q)); return agent.Ask(cfg.ClaudeModel, "Answer for a small on-screen panel. Give only the answer, with no introduction.", c, 1500, CancellationToken.None);
            };
            watcher.OnStatus = t => Ui(() => { if (t != null) Line("  " + t, Look.Soft); Ready(); });
            Text = "Handsfree"; Font = Look.F(9.5f); BackColor = Look.Back; ForeColor = Look.Ink; TopMost = true;
            AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(360, 460); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.Manual;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }

            status = new Label { Bounds = new Rectangle(16, 12, 328, 24), Font = Look.F(11, true), AutoEllipsis = true };
            listen = Look.Btn("Start listening", Look.Go, Color.White); listen.Bounds = new Rectangle(16, 44, 222, 42);
            stop = Look.Btn("Stop (Esc)", Color.White, Look.Halt); stop.Bounds = new Rectangle(246, 44, 98, 42); stop.Font = Look.F(9, true);
            level = new LevelBar { Bounds = new Rectangle(16, 94, 328, 4) };
            log = new RichTextBox { Bounds = new Rectangle(16, 110, 328, 262), ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Look.Back, ForeColor = Look.Ink, Font = Look.F(9.5f), TabStop = false, DetectUrls = false };
            input = new TextBox { Bounds = new Rectangle(16, 384, 262, 28), Font = Look.F(10.5f) };
            var go = Look.Btn("Go", Color.White, Look.Go); go.Bounds = new Rectangle(286, 383, 58, 28);
            cost = new Label { Bounds = new Rectangle(16, 428, 240, 20), ForeColor = Look.Soft, Font = Look.F(8.5f) };
            var set = new LinkLabel { Text = "Settings", Bounds = new Rectangle(274, 426, 70, 20), TextAlign = ContentAlignment.TopRight, LinkColor = Look.Go };
            Controls.AddRange(new Control[] { input, go, listen, stop, set, status, level, log, cost });

            listen.Click += delegate { ToggleVoice(); };
            stop.Click += delegate { StopWork(); };
            go.Click += delegate { Submit(); };
            input.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Submit(); } };
            set.LinkClicked += delegate { OpenSettings(); };
            agent.OnStep = s => doing = s; agent.OnStep += s => Ui(() => { if (busy) { status.Text = s; Line("  " + s, Look.Soft); } });
            agent.OnCost = c => Ui(() => { taskCost += c; total += c; ShowCost(); });
            mic.OnData = OnMic;
            Shown += delegate { Place(); Ready(); ShowCost(); if (cfg.ClaudeKey.Length == 0) OpenSettings(); else input.Focus(); };
            FormClosing += delegate { StopWork(); StopVoice(); speaker.Close(); };
        }
        readonly string geminiUrl;

        void Place() { var a = Screen.PrimaryScreen.WorkingArea; Location = new Point(a.Right - Width - 16, a.Top + 16); }
        void Ui(Action a) { if (!IsDisposed && IsHandleCreated) try { BeginInvoke(a); } catch (InvalidOperationException) { } }
        void Line(string s, Color c, bool bold = false)
        {
            if (log.TextLength > 40000) log.Clear();
            log.SelectionStart = log.TextLength; log.SelectionLength = 0; log.SelectionColor = c; log.SelectionFont = Look.F(9.5f, bold);
            log.AppendText(s + "\n"); log.ScrollToCaret();
        }
        void ShowCost() { cost.Text = string.Format(System.Globalization.CultureInfo.InvariantCulture, "Claude: ${0:0.000} last, ${1:0.00} in all", taskCost, total); }
        void Ready()
        {
            stop.Enabled = busy || watcher.Running || overlay.Any;
            if (!busy) { status.ForeColor = Look.Ink; status.Text = watcher.Running ? "Watching the screen" : live != null ? "Listening" : cfg.GeminiKey.Length > 0 ? "Ready" : "Ready. Type a request"; }
        }

        void OpenSettings()
        {
            using (var f = new SettingsForm(cfg))
                if (f.ShowDialog(this) == DialogResult.OK && live != null) { StopVoice(); ToggleVoice(); }
            Ready();
        }

        // ---------- shared between the voice and Claude ----------
        void Note(string who, string what) { lock (talk) { talk.Add(who + ": " + what); while (talk.Count > 8) talk.RemoveAt(0); } }
        string Talk() { lock (talk) return string.Join("\n", talk); }
        void Say(string t) { var v = voice; if (v != null) v.Tell("SAY: " + t); else Ui(() => Line(t, Look.Go, true)); }

        string Extra(string tool, object input, CancellationToken ct)
        {
            string r;
            if (tool == "overlay") { var w = desk as WindowsDesktop; r = overlay.Apply(input, w != null ? w.View : new Rectangle(0, 0, 1536, 864), w != null ? w.ViewScale : 1); }
            else if (tool == "watch") r = watcher.Tool(input);
            else if (tool == "panel") r = panels.Tool(input, ct);
            else throw new StepException("Unknown tool " + tool + ".");
            Ui(() => stop.Enabled = busy || watcher.Running || overlay.Any); return r;
        }

        string Status()
        {
            return (busy ? "WORKING on: " + current + ". Now: " + doing + "." : "IDLE. Last result: " + lastResult) + "\n" + watcher.Describe() + overlay.Describe() + panels.Describe(false);
        }

        /// <summary>The voice's tools. Runs off the window thread.</summary>
        string VoiceCall(string name, object args)
        {
            switch (name)
            {
                case "do_task":
                    var t = (Json.Str(args, "task") ?? "").Trim();
                    if (t.Length == 0) return "No task was given.";
                    bool adding = busy; Ui(() => Begin(t));
                    return adding ? "Added to the work in progress. Say nothing now." : "Started. Say nothing now. The result will come in a SAY message.";
                case "stop_task": Ui(StopWork); return "Stopped.";
                case "get_status": return Status();
                case "panel_action": return panels.Action(null, Json.Str(args, "action"), Json.Str(args, "value") ?? "");
                case "update_overlay":
                    var u = Json.Obj("id", Json.Str(args, "id")); if (!string.IsNullOrEmpty(Json.Str(args, "text"))) u["text"] = Json.Str(args, "text"); if (!string.IsNullOrEmpty(Json.Str(args, "color"))) u["color"] = Json.Str(args, "color");
                    return overlay.Update(u) ? "Changed." : "There is no such item. " + overlay.Describe() + " Use do_task instead.";
                default: return "Unknown tool.";
            }
        }

        // ---------- work ----------
        void Submit()
        {
            var t = input.Text.Trim(); if (t.Length == 0) return;
            input.Clear(); Line("You: " + t, Look.Ink, true); Begin(t);
        }

        async void Begin(string task)
        {
            if (cfg.ClaudeKey.Length == 0) { OpenSettings(); if (cfg.ClaudeKey.Length == 0) return; }
            if (busy) { agent.Add(task); Line("  Added to the current task", Look.Soft); return; }
            busy = true; current = task; doing = "thinking"; taskCost = 0; work = new CancellationTokenSource(); Ready(); status.Text = "Working out what to do"; status.ForeColor = Look.Go;
            var ct = work.Token; string result; bool bad = false;
            try
            {
                result = await Task.Run(async () =>
                {
                    var w = desk as WindowsDesktop; if (w != null) { w.LeaveOwnWindow(); Thread.Sleep(120); }
                    return await agent.Run(task, ct);
                });
            }
            catch (OperationCanceledException) { result = ct.IsCancellationRequested ? "Stopped." : "Claude took too long to answer."; bad = true; }
            catch (Exception e) { result = e is StepException ? e.Message : "Something went wrong: " + e.Message; bad = true; }
            if (bad) agent.Remember(task, result);
            lastResult = result; busy = false; Line(result, bad ? Look.Halt : Look.Go, true); Ready();
            if (voice != null && !ct.IsCancellationRequested) voice.Tell("SAY: " + result + "\n[" + (overlay.Any ? overlay.Describe() : "") + panels.Describe(false) + "]");
            var late = agent.TakeLate(); if (late != null && !ct.IsCancellationRequested) Begin(late);
        }

        void StopWork() { bool idle = !busy && !watcher.Running; watcher.Stop(); if (idle) overlay.Clear(); if (busy && work != null) { status.Text = "Stopping"; work.Cancel(); } speaker.Clear(); if (!busy) Ready(); }

        // ---------- voice ----------
        void ToggleVoice()
        {
            if (live != null) { StopVoice(); Ready(); return; }
            if (cfg.GeminiKey.Length == 0) { MessageBox.Show(this, "Add a Gemini API key in Settings to use voice. You can still type requests.", "Handsfree"); return; }
            live = new CancellationTokenSource(); silent = 0;
            var v = voice = new GeminiVoice(cfg); if (geminiUrl != null) v.Url = geminiUrl;
            v.OnCall = VoiceCall; v.OnSpoke = t => Note("You (voice)", t);
            v.OnHeard = t => { Note("User", t); Ui(() => Line("You: " + t, Look.Ink, true)); };
            v.OnAudio = speaker.Play;
            v.OnInterrupted = speaker.Clear;
            v.OnReady = ok => Ui(() => { if (voice == v && !busy) status.Text = ok ? "Listening" : "Reconnecting"; });
            listen.Text = "Stop listening"; listen.BackColor = Look.Ink; status.Text = "Connecting to Gemini";
            var ct = live.Token;
            Task.Run(async () =>
            {
                try { mic.Start(); await v.Run(ct); }
                catch (Exception e) { Ui(() => { if (voice != v) return; StopVoice(); Ready(); Line(e.Message, Look.Halt, true); }); }
            });
        }
        void StopVoice()
        {
            if (live == null) return;
            live.Cancel(); live = null; voice = null; mic.Stop(); speaker.Clear();
            listen.Text = "Start listening"; listen.BackColor = Look.Go; level.Set(0);
        }
        void OnMic(byte[] pcm)
        {
            var v = voice; if (v == null) return;
            double l = Mic.Level(pcm);
            // While Gemini is talking, send silence so it does not hear itself through the speakers.
            v.SendAudio(speaker.Talking ? new byte[pcm.Length] : pcm);
            if (l == 0) { if (++silent == 100) Ui(() => Line("No sound is coming from the microphone. Check that it is not muted, and that Windows lets desktop apps use it.", Look.Halt)); } else silent = 0;
            if ((DateTime.UtcNow - lastLevel).TotalMilliseconds > 90) { lastLevel = DateTime.UtcNow; Ui(() => level.Set(live == null ? 0 : l)); }
        }

        // ---------- Windows glue ----------
        public void AttachWindows(WindowsDesktop w)
        {
            w.OwnWindow = Handle;
            Native.SetWindowDisplayAffinity(Handle, 0x11);   // keep this window out of Claude's screenshots
            w.AvoidPoint = p => { if (IsHandleCreated) Invoke((Action)(() => StepAside(p))); };
            new OverlayWindow(overlay);
            panels.ShowWindow = (url, title, pw, ph, pos) => Panels.OpenInEdge(url, title, pw, ph, pos, Screen.FromRectangle(w.View).WorkingArea, System.IO.Path.Combine(Settings.Dir, "edge"));
            hook = (code, wp, lp) =>
            {
                if (code >= 0 && (busy || watcher.Running) && (int)wp == 0x100)
                {
                    var k = (Native.KBDLL)Marshal.PtrToStructure(lp, typeof(Native.KBDLL));
                    if (k.vk == 0x1B && (k.flags & 0x10) == 0) { Ui(StopWork); return (IntPtr)1; }   // a real Esc press, not one Claude sent
                }
                return Native.CallNextHookEx(IntPtr.Zero, code, wp, lp);
            };
            Native.SetWindowsHookEx(13, hook, Native.GetModuleHandle(null), 0);
        }
        void StepAside(Point p)
        {
            var me = Bounds; me.Inflate(12, 12); if (!me.Contains(p)) return;
            var a = Screen.FromPoint(p).WorkingArea;
            Left = p.X > a.Left + a.Width / 2 ? a.Left + 16 : a.Right - Width - 16;
        }
    }

#if !NOMAIN
    static class Program
    {
        [STAThread]
        static void Main()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            ServicePointManager.Expect100Continue = false;
            bool first;
            using (new Mutex(true, "Handsfree.SingleInstance", out first))
            {
                if (!first) { MessageBox.Show("Handsfree is already open.", "Handsfree"); return; }
                // Use real pixels, so clicks land correctly on scaled displays.
                try { if (!Native.SetProcessDpiAwarenessContext((IntPtr)(-4))) Native.SetProcessDPIAware(); } catch (EntryPointNotFoundException) { Native.SetProcessDPIAware(); }
                Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
                var desk = new WindowsDesktop(); var form = new MainForm(desk, null, null);
                form.HandleCreated += delegate { form.AttachWindows(desk); };
                Application.Run(form);
            }
        }
    }
#endif
}
