using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Handsfree
{
    public static class Native
    {
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] public struct MOUSEINPUT { public int dx, dy; public int data; public uint flags, time; public IntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] public struct KEYBDINPUT { public ushort vk, scan; public uint flags, time; public IntPtr extra; }
        [StructLayout(LayoutKind.Explicit)] public struct UNION { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
        [StructLayout(LayoutKind.Sequential)] public struct INPUT { public uint type; public UNION u; }
        [StructLayout(LayoutKind.Sequential)] public struct KBDLL { public uint vk, scan, flags, time; public IntPtr extra; }
        public delegate bool EnumProc(IntPtr h, IntPtr l);
        public delegate IntPtr HookProc(int code, IntPtr w, IntPtr l);

        [DllImport("user32.dll", SetLastError = true)] public static extern uint SendInput(uint n, INPUT[] i, int size);
        [DllImport("user32.dll")] public static extern int GetSystemMetrics(int i);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr h);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint flags);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc p, IntPtr l);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string cls, string name);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] public static extern bool AttachThreadInput(uint a, uint b, bool on);
        [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr v);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern bool SetWindowDisplayAffinity(IntPtr h, uint a);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int size);
        [DllImport("winmm.dll")] public static extern uint timeBeginPeriod(uint ms);
        [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr SetWindowsHookEx(int id, HookProc p, IntPtr mod, uint tid);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr h, int c, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string n);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);

        public static string Title(IntPtr h) { var s = new StringBuilder(300); GetWindowText(h, s, 300); return s.ToString(); }
        public static string Class(IntPtr h) { var s = new StringBuilder(200); GetClassName(h, s, 200); return s.ToString(); }
        public static uint Pid(IntPtr h) { uint p; GetWindowThreadProcessId(h, out p); return p; }
    }

    // ---- UI Automation: Windows' own live list of what is on screen. Method order must match Windows. ----
    [ComImport, Guid("14314595-b4bc-4055-95f2-58f2e42c9855"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IUIAutomationElementArray { int Length(); IUIAutomationElement GetElement(int i); }

    [ComImport, Guid("b32a92b5-bc25-4078-9c08-d7ee95c48e03"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IUIAutomationCacheRequest { void AddProperty(int id); void AddPattern(int id); }

    [ComImport, Guid("352ffba8-0973-437c-a61f-f64cafd81df9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IUIAutomationCondition { }

    [ComImport, Guid("d22108aa-8ac5-49a5-837b-37bbb3d7591e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IUIAutomationElement
    {
        void SetFocus();
        void _GetRuntimeId();
        void _FindFirst(); void _FindAll(); void _FindFirstBuildCache();
        [return: MarshalAs(UnmanagedType.Interface)] IUIAutomationElementArray FindAllBuildCache(int scope, IUIAutomationCondition c, IUIAutomationCacheRequest r);
        void _BuildUpdatedCache();
        [return: MarshalAs(UnmanagedType.Struct)] object GetCurrentPropertyValue(int id);
        void _GetCurrentPropertyValueEx();
        [return: MarshalAs(UnmanagedType.Struct)] object GetCachedPropertyValue(int id);
    }

    [ComImport, Guid("30cbe57d-d9d0-452a-ab13-7ac5ac4825ee"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IUIAutomation
    {
        void _CompareElements(); void _CompareRuntimeIds(); void _GetRootElement();
        IUIAutomationElement ElementFromHandle(IntPtr h);
        void _ElementFromPoint(); void _GetFocusedElement(); void _GetRootElementBuildCache(); void _ElementFromHandleBuildCache();
        void _ElementFromPointBuildCache(); void _GetFocusedElementBuildCache(); void _CreateTreeWalker();
        void _ControlViewWalker(); void _ContentViewWalker(); void _RawViewWalker(); void _RawViewCondition();
        IUIAutomationCondition ControlViewCondition();
        void _ContentViewCondition();
        IUIAutomationCacheRequest CreateCacheRequest();
        void _CreateTrueCondition(); void _CreateFalseCondition();
        IUIAutomationCondition CreatePropertyCondition(int id, [MarshalAs(UnmanagedType.Struct)] object v);
        void _CreatePropertyConditionEx();
        IUIAutomationCondition CreateAndCondition(IUIAutomationCondition a, IUIAutomationCondition b);
    }

    public class WindowsDesktop : IDesktop
    {
        const int Rect = 30001, Kind = 30003, Name = 30005, Focus = 30008, Enabled = 30010, Password = 30019, Offscreen = 30022,
                  Value = 30045, Expand = 30070, Selected = 30079, Toggle = 30086;
        static readonly int[] Wanted = { Rect, Kind, Name, Focus, Enabled, Password, Value, Expand, Selected, Toggle };
        static readonly Dictionary<int, string> Kinds = new Dictionary<int, string> {
            {50000,"button"},{50002,"checkbox"},{50003,"combo box"},{50004,"text field"},{50005,"link"},{50006,"image"},{50007,"list item"},
            {50011,"menu item"},{50013,"radio button"},{50015,"slider"},{50016,"spinner"},{50019,"tab"},{50020,"text"},{50024,"tree item"},
            {50025,"custom"},{50026,"group"},{50029,"row"},{50030,"document"},{50031,"split button"},{50033,"pane"},{50035,"column header"} };

        class Item { public IUIAutomationElement El; public Rectangle R; }
        readonly Dictionary<int, Item> items = new Dictionary<int, Item>();
        Rectangle screen = System.Windows.Forms.Screen.PrimaryScreen.Bounds; double scale = 1;
        IUIAutomation uia;
        readonly HashSet<ushort> held = new HashSet<ushort>(); bool mouseHeld;
        public IntPtr OwnWindow;
        public Action<Point> AvoidPoint = delegate { };   // lets the app move its own window out of the way

        public WindowsDesktop() { Native.timeBeginPeriod(1); }

        // ---------- seeing ----------
        void PickScreen(IntPtr fg)
        {
            screen = (fg == IntPtr.Zero ? System.Windows.Forms.Screen.PrimaryScreen : System.Windows.Forms.Screen.FromHandle(fg)).Bounds;
            scale = Math.Min(1.0, 1568.0 / Math.Max(screen.Width, screen.Height));
        }
        Point ToScreen(double x, double y)
        {
            if (x < 0 || y < 0 || x > screen.Width * scale + 1 || y > screen.Height * scale + 1) throw new StepException("Point " + x + "," + y + " is outside the screen.");
            return new Point(screen.X + (int)Math.Round(x / scale), screen.Y + (int)Math.Round(y / scale));
        }

        static bool Shown(IntPtr h)
        {
            if (!Native.IsWindowVisible(h) || Native.IsIconic(h)) return false;
            int cloaked; if (Native.DwmGetWindowAttribute(h, 14, out cloaked, 4) == 0 && cloaked != 0) return false;
            Native.RECT r; return Native.GetWindowRect(h, out r) && r.R - r.L > 5 && r.B - r.T > 5;
        }
        List<IntPtr> TopWindows(bool includeMinimised)
        {
            var list = new List<IntPtr>();
            Native.EnumWindows((h, l) => { if (h != OwnWindow && Native.Pid(h) != ownPid && (Shown(h) || (includeMinimised && Native.IsWindowVisible(h) && Native.IsIconic(h)))) list.Add(h); return true; }, IntPtr.Zero);
            return list;
        }
        readonly uint ownPid = (uint)Process.GetCurrentProcess().Id;

        static string ProcName(IntPtr h) { try { using (var p = Process.GetProcessById((int)Native.Pid(h))) return p.ProcessName; } catch (Exception) { return "?"; } }

        public string Read()
        {
            var fg = Native.GetForegroundWindow();
            if (fg != IntPtr.Zero && Native.Pid(fg) == ownPid) { var t = TopWindows(false); fg = t.Find(h => Native.Title(h).Length > 0 && Native.Class(h) != "Shell_TrayWnd"); }
            PickScreen(fg);
            items.Clear();
            var sb = new StringBuilder();
            sb.AppendFormat("Size {0}x{1}\n", (int)(screen.Width * scale), (int)(screen.Height * scale));
            int id = 1;
            if (fg == IntPtr.Zero) sb.Append("No active window.\n");
            else
            {
                sb.AppendFormat("ACTIVE WINDOW \"{0}\" ({1})\n", Clip(Native.Title(fg), 100), ProcName(fg));
                int before = id;
                Dump(fg, sb, ref id, 300);
                if (id - before < 12 && IsBrowser(fg)) { Thread.Sleep(700); id = before; items.Clear(); sb.Append("(read again)\n"); Dump(fg, sb, ref id, 300); }
                // Menus and pop-ups are separate windows that sit above the active one.
                int extra = 0;
                foreach (var h in TopWindows(false))
                {
                    if (h == fg || extra >= 4) break;
                    var c = Native.Class(h);
                    if (c == "Shell_TrayWnd" || c == "Shell_SecondaryTrayWnd" || c.StartsWith("tooltips")) continue;
                    var part = new StringBuilder(); int was = id;
                    Dump(h, part, ref id, 80);
                    if (id == was) continue;
                    extra++; sb.AppendFormat("POP-UP \"{0}\"\n", Clip(Native.Title(h), 60)).Append(part);
                }
            }
            var others = new List<string>();
            foreach (var h in TopWindows(true)) { var t = Native.Title(h); if (h != fg && t.Length > 0 && t != "Program Manager" && others.Count < 15) others.Add("\"" + Clip(t, 60) + "\""); }
            if (others.Count > 0) sb.Append("OTHER WINDOWS ").Append(string.Join(", ", others)).Append('\n');
            if (items.Count < 5) sb.Append("This window shares few details, so use screenshot if you need to see it.\n");
            return sb.ToString();
        }
        static bool IsBrowser(IntPtr h) { var c = Native.Class(h); return c.StartsWith("Chrome_WidgetWin") || c == "MozillaWindowClass"; }
        static string Clip(string s, int n) { s = (s ?? "").Replace('\r', ' ').Replace('\n', ' ').Replace("\"", "'").Trim(); return s.Length <= n ? s : s.Substring(0, n) + "…"; }

        class Found { public IUIAutomationElement El; public Rectangle R; public int K; public string N, V, State; }

        void Dump(IntPtr h, StringBuilder sb, ref int id, int max)
        {
            List<Found> found = null; string err = null;
            // A frozen app must not freeze us, so give up on it after a few seconds.
            var job = Task.Run(() => { try { return Query(h); } catch (Exception e) { err = e.Message; return null; } });
            if (job.Wait(6000)) found = job.Result; else err = "it did not answer in time";
            if (found == null) { sb.Append("(Could not read this window: ").Append(err).Append(")\n"); return; }
            int shown = 0, texts = 0; string lastText = null;
            foreach (var f in found)
            {
                bool plain = f.K == 50020 || f.K == 50006;
                if (plain && (texts >= max / 2 || f.N == lastText)) continue;
                if (shown >= max) { sb.Append("(More items not listed. Scroll or use screenshot.)\n"); break; }
                if (plain) texts++;
                shown++; lastText = f.N;
                items[id] = new Item { El = f.El, R = f.R };
                sb.AppendFormat("[{0}] {1} \"{2}\" @{3},{4} {5}x{6}", id++, Kinds[f.K], Clip(f.N, 90),
                    (int)((f.R.X + f.R.Width / 2 - screen.X) * scale), (int)((f.R.Y + f.R.Height / 2 - screen.Y) * scale), (int)(f.R.Width * scale), (int)(f.R.Height * scale));
                if (!string.IsNullOrEmpty(f.V) && f.V != f.N) sb.Append(" value=\"").Append(Clip(f.V, 120)).Append('"');
                sb.Append(f.State).Append('\n');
            }
        }

        static bool Is(object o) { return o is bool && (bool)o; }
        static int Int(object o) { return o is int ? (int)o : -1; }

        List<Found> Query(IntPtr h)
        {
            if (uia == null) uia = (IUIAutomation)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("ff48dba4-60ef-4201-aa87-54103eef594e")));
            var req = uia.CreateCacheRequest();
            foreach (var p in Wanted) req.AddProperty(p);
            var cond = uia.CreateAndCondition(uia.ControlViewCondition(), uia.CreatePropertyCondition(Offscreen, false));
            var all = uia.ElementFromHandle(h).FindAllBuildCache(4 /* descendants */, cond, req);
            var list = new List<Found>(); int n = Math.Min(all.Length(), 4000);
            for (int i = 0; i < n; i++)
            {
                try
                {
                    var el = all.GetElement(i);
                    int k = Int(el.GetCachedPropertyValue(Kind));
                    if (!Kinds.ContainsKey(k)) continue;
                    var name = el.GetCachedPropertyValue(Name) as string ?? "";
                    // Containers only matter when named; canvases are usually named panes, groups or custom items.
                    if (name.Trim().Length == 0 && (k == 50020 || k == 50006 || k == 50025 || k == 50026 || k == 50033 || k == 50007)) continue;
                    var r = el.GetCachedPropertyValue(Rect) as double[];
                    if (r == null || r.Length < 4 || double.IsInfinity(r[0]) || r[2] < 2 || r[3] < 2) continue;
                    var box = Rectangle.Intersect(new Rectangle((int)r[0], (int)r[1], (int)r[2], (int)r[3]), screen);
                    if (box.Width < 2 || box.Height < 2) continue;
                    var st = new StringBuilder();
                    if (el.GetCachedPropertyValue(Enabled) is bool && !Is(el.GetCachedPropertyValue(Enabled))) st.Append(" disabled");
                    if (Is(el.GetCachedPropertyValue(Focus))) st.Append(" focused");
                    if (k == 50002 || k == 50000) { if (Int(el.GetCachedPropertyValue(Toggle)) == 1) st.Append(" on"); }
                    if (k != 50004 && Is(el.GetCachedPropertyValue(Selected))) st.Append(" selected");
                    if (Int(el.GetCachedPropertyValue(Expand)) == 1) st.Append(" open");
                    bool secret = Is(el.GetCachedPropertyValue(Password));
                    if (secret) st.Append(" password-field");
                    var val = !secret && (k == 50003 || k == 50004 || k == 50015 || k == 50016 || k == 50030) ? el.GetCachedPropertyValue(Value) as string : null;
                    list.Add(new Found { El = el, R = box, K = k, N = name, V = val, State = st.ToString() });
                }
                catch (COMException) { }
            }
            return list;
        }

        public Rectangle View { get { return screen; } }
        public double ViewScale { get { return scale; } }

        static byte[] Jpeg(Bitmap b, long quality)
        {
            using (var ms = new MemoryStream())
            {
                var ps = new EncoderParameters(1); ps.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, quality);
                b.Save(ms, Array.Find(ImageCodecInfo.GetImageEncoders(), c => c.MimeType == "image/jpeg"), ps); return ms.ToArray();
            }
        }
        /// <summary>A smaller picture for live watching, plus a tiny grey one to tell whether anything moved.</summary>
        public byte[] Frame(double[] region, int maxSide, out byte[] thumb)
        {
            var scr = screen; double sc = scale; var r = scr;
            if (region != null) r = Rectangle.Intersect(scr, new Rectangle(scr.X + (int)(region[0] / sc), scr.Y + (int)(region[1] / sc), (int)(region[2] / sc), (int)(region[3] / sc)));
            if (r.Width < 8 || r.Height < 8) r = scr;
            double k = Math.Min(1.0, (double)maxSide / Math.Max(r.Width, r.Height));
            using (var full = new Bitmap(r.Width, r.Height, PixelFormat.Format24bppRgb))
            using (var small = new Bitmap(Math.Max(1, (int)(r.Width * k)), Math.Max(1, (int)(r.Height * k)), PixelFormat.Format24bppRgb))
            using (var tiny = new Bitmap(48, 27, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(full)) g.CopyFromScreen(r.Location, Point.Empty, r.Size);
                using (var g = Graphics.FromImage(small)) { g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.DrawImage(full, new Rectangle(Point.Empty, small.Size)); }
                using (var g = Graphics.FromImage(tiny)) { g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.DrawImage(small, new Rectangle(0, 0, 48, 27)); }
                thumb = new byte[48 * 27]; for (int y = 0; y < 27; y++) for (int x = 0; x < 48; x++) { var c = tiny.GetPixel(x, y); thumb[y * 48 + x] = (byte)((c.R + c.G + c.B) / 3); }
                return Jpeg(small, 75);
            }
        }

        public byte[] Screenshot()
        {
            using (var full = new Bitmap(screen.Width, screen.Height, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(full)) g.CopyFromScreen(screen.Location, Point.Empty, screen.Size);
                using (var small = new Bitmap((int)(screen.Width * scale), (int)(screen.Height * scale), PixelFormat.Format24bppRgb))
                using (var ms = new MemoryStream())
                {
                    using (var g = Graphics.FromImage(small)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(full, new Rectangle(Point.Empty, small.Size)); }
                    var ps = new EncoderParameters(1); ps.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 85L);
                    small.Save(ms, Array.Find(ImageCodecInfo.GetImageEncoders(), c => c.MimeType == "image/jpeg"), ps);
                    return ms.ToArray();
                }
            }
        }

        // ---------- doing ----------
        static void Pause(int ms, CancellationToken ct) { if (ct.WaitHandle.WaitOne(ms)) ct.ThrowIfCancellationRequested(); }

        static void Send(params Native.INPUT[] i)
        {
            if (Native.SendInput((uint)i.Length, i, Marshal.SizeOf(typeof(Native.INPUT))) != i.Length)
                throw new StepException("Windows blocked the input. The screen may be locked, or the app may be running as administrator.");
        }
        static Native.INPUT Mouse(uint flags, int dx = 0, int dy = 0, int data = 0) { var i = new Native.INPUT { type = 0 }; i.u.mi = new Native.MOUSEINPUT { dx = dx, dy = dy, data = data, flags = flags }; return i; }
        static Native.INPUT Key(ushort vk, ushort scan, uint flags) { var i = new Native.INPUT { type = 1 }; i.u.ki = new Native.KEYBDINPUT { vk = vk, scan = scan, flags = flags }; return i; }

        static void MoveTo(Point p)
        {
            int vx = Native.GetSystemMetrics(76), vy = Native.GetSystemMetrics(77), vw = Native.GetSystemMetrics(78), vh = Native.GetSystemMetrics(79);
            Send(Mouse(0x0001 | 0x8000 | 0x4000, Abs(p.X - vx, vw), Abs(p.Y - vy, vh)));
        }
        public static int Abs(int v, int size) { return (int)((v * 65536L + size - 1) / size); }

        void Down(ushort vk) { held.Add(vk); Send(Key(vk, 0, Ext(vk))); }
        void Up(ushort vk) { Send(Key(vk, 0, Ext(vk) | 2)); held.Remove(vk); }
        static uint Ext(ushort vk) { return (vk >= 0x21 && vk <= 0x28) || vk == 0x2D || vk == 0x2E || vk == 0x5B ? 1u : 0u; }

        /// <summary>Let go of anything still held down, for example after Stop.</summary>
        public void Release()
        {
            try
            {
                foreach (var k in new List<ushort>(held)) Up(k);
                if (mouseHeld) { mouseHeld = false; Send(Mouse(0x0004)); }
            }
            catch (StepException) { }
        }

        static readonly Dictionary<string, ushort> Keys = new Dictionary<string, ushort>(StringComparer.OrdinalIgnoreCase) {
            {"ctrl",0x11},{"control",0x11},{"shift",0x10},{"alt",0x12},{"win",0x5B},{"windows",0x5B},{"super",0x5B},{"enter",0x0D},{"return",0x0D},{"tab",0x09},
            {"esc",0x1B},{"escape",0x1B},{"space",0x20},{"backspace",0x08},{"delete",0x2E},{"del",0x2E},{"insert",0x2D},{"home",0x24},{"end",0x23},
            {"pageup",0x21},{"pgup",0x21},{"pagedown",0x22},{"pgdn",0x22},{"up",0x26},{"down",0x28},{"left",0x25},{"right",0x27},{"printscreen",0x2C},{"menu",0x5D},{"apps",0x5D},
            {"volumeup",0xAF},{"volumedown",0xAE},{"volumemute",0xAD},{"mute",0xAD},{"playpause",0xB3},{"nexttrack",0xB0},{"prevtrack",0xB1},
            {"plus",0xBB},{"=",0xBB},{"minus",0xBD},{"-",0xBD},{",",0xBC},{"comma",0xBC},{".",0xBE},{"period",0xBE},{"/",0xBF},{";",0xBA},{"'",0xDE},{"[",0xDB},{"]",0xDD},{"\\",0xDC},{"`",0xC0} };

        public static ushort[] ParseKeys(string s)
        {
            var r = new List<ushort>();
            foreach (var raw in (s ?? "").Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var k = raw.Trim().Replace("_", ""); ushort vk; int f;
                if (Keys.TryGetValue(k, out vk)) r.Add(vk);
                else if (k.Length == 1 && char.IsLetterOrDigit(k[0]) && k[0] < 128) r.Add(char.ToUpperInvariant(k[0]));
                else if (k.Length > 1 && (k[0] == 'f' || k[0] == 'F') && int.TryParse(k.Substring(1), out f) && f >= 1 && f <= 24) r.Add((ushort)(0x6F + f));
                else throw new StepException("Unknown key \"" + raw + "\".");
            }
            if (r.Count == 0) throw new StepException("No keys were given.");
            return r.ToArray();
        }
        void Press(string keys, int times, CancellationToken ct)
        {
            var ks = ParseKeys(keys);
            for (int n = 0; n < times; n++)
            {
                try { foreach (var k in ks) { Down(k); } Pause(15, ct); }
                finally { for (int i = ks.Length - 1; i >= 0; i--) if (held.Contains(ks[i])) Up(ks[i]); }
                Pause(35, ct);
            }
        }

        Point Target(Dictionary<string, object> s, bool required, out bool given)
        {
            given = true;
            var id = Json.Num(s, "id");
            if (id.HasValue)
            {
                Item it;
                if (!items.TryGetValue((int)id.Value, out it)) throw new StepException("There is no item " + id + " in the newest list.");
                var r = it.R;
                try
                {
                    // Ask Windows where it is right now, in case it moved.
                    var now = it.El.GetCurrentPropertyValue(Rect) as double[];
                    if (now == null || now.Length < 4 || double.IsInfinity(now[0]) || now[2] < 1) throw new StepException("Item " + id + " is no longer on screen.");
                    r = Rectangle.Intersect(new Rectangle((int)now[0], (int)now[1], (int)now[2], (int)now[3]), screen);
                    if (r.Width < 1 || r.Height < 1) throw new StepException("Item " + id + " is off the screen. Scroll to it first.");
                }
                catch (COMException) { throw new StepException("Item " + id + " is gone. Use the new list."); }
                return new Point(r.X + r.Width / 2, r.Y + r.Height / 2);
            }
            var x = Json.Num(s, "x"); var y = Json.Num(s, "y");
            if (x.HasValue && y.HasValue) return ToScreen(x.Value, y.Value);
            if (required) throw new StepException("This step needs an id, or x and y.");
            given = false; return Point.Empty;
        }

        void Click(Point p, string button, int count, string hold, CancellationToken ct)
        {
            AvoidPoint(p);
            uint d = 0x0002, u = 0x0004;
            if (button == "right") { d = 0x0008; u = 0x0010; } else if (button == "middle") { d = 0x0020; u = 0x0040; }
            var mods = string.IsNullOrEmpty(hold) ? new ushort[0] : ParseKeys(hold);
            MoveTo(p); Pause(25, ct);
            foreach (var m in mods) Down(m);
            for (int i = 0; i < Math.Max(1, Math.Min(count, 3)); i++) { Send(Mouse(d), Mouse(u)); Thread.Sleep(30); }
            foreach (var m in mods) Up(m);
        }

        void Stroke(List<Point> pts, CancellationToken ct)
        {
            if (pts.Count < 2) throw new StepException("A stroke needs at least two points.");
            foreach (var p in pts) AvoidPoint(p);
            MoveTo(pts[0]); Pause(20, ct);
            mouseHeld = true; Send(Mouse(0x0002)); Pause(15, ct);
            try
            {
                for (int i = 1; i < pts.Count; i++)
                {
                    var a = pts[i - 1]; var b = pts[i];
                    int n = Math.Max(1, (int)(Math.Sqrt(Math.Pow(b.X - a.X, 2) + Math.Pow(b.Y - a.Y, 2)) / 8));
                    for (int k = 1; k <= n; k++) { MoveTo(new Point(a.X + (b.X - a.X) * k / n, a.Y + (b.Y - a.Y) * k / n)); Pause(2, ct); }
                }
                Pause(15, ct);
            }
            finally { mouseHeld = false; Send(Mouse(0x0004)); }
            Pause(20, ct);
        }

        void TypeText(string text, CancellationToken ct)
        {
            foreach (var c in text.Replace("\r\n", "\n"))
            {
                if (c == '\n' || c == '\t') { ushort vk = (ushort)(c == '\n' ? 0x0D : 0x09); Send(Key(vk, 0, 0), Key(vk, 0, 2)); }
                else Send(Key(0, c, 4), Key(0, c, 4 | 2));
                Pause(3, ct);
            }
        }

        static bool ToFront(IntPtr h)
        {
            if (Native.IsIconic(h)) Native.ShowWindow(h, 9);
            for (int i = 0; i < 3; i++)
            {
                if (Native.GetForegroundWindow() == h) return true;
                uint x, me = Native.GetCurrentThreadId(), other = Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out x);
                bool joined = other != 0 && other != me && Native.AttachThreadInput(me, other, true);
                if (i > 0) Send(Key(0xE8, 0, 0), Key(0xE8, 0, 2));   // an unused key, which makes Windows allow the switch
                Native.BringWindowToTop(h); Native.SetForegroundWindow(h);
                if (joined) Native.AttachThreadInput(me, other, false);
                Thread.Sleep(80);
            }
            return Native.GetForegroundWindow() == h;
        }

        /// <summary>Give the keyboard back to the window the user was in before they typed to us.</summary>
        public void LeaveOwnWindow()
        {
            if (Native.Pid(Native.GetForegroundWindow()) != ownPid) return;
            var h = TopWindows(false).Find(w => Native.Title(w).Length > 0 && Native.Class(w) != "Shell_TrayWnd");
            if (h != IntPtr.Zero) ToFront(h);
        }

        static readonly Dictionary<string, string> Apps = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
            {"chrome","chrome"},{"google chrome","chrome"},{"edge","msedge"},{"microsoft edge","msedge"},{"firefox","firefox"},{"paint","mspaint"},{"notepad","notepad"},
            {"calculator","calc"},{"explorer","explorer"},{"file explorer","explorer"},{"word","winword"},{"microsoft word","winword"},{"excel","excel"},{"microsoft excel","excel"},
            {"powerpoint","powerpnt"},{"microsoft powerpoint","powerpnt"},{"outlook","outlook"},{"settings","ms-settings:"},{"task manager","taskmgr"},{"snipping tool","snippingtool"} };

        string Open(string target, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(target)) throw new StepException("open needs a target.");
            target = target.Trim(); string cmd;
            if (!Apps.TryGetValue(target, out cmd)) cmd = target;
            if (System.Text.RegularExpressions.Regex.IsMatch(cmd, @"^[\w-]+(\.[\w-]+)*\.(com|org|net|in|io|ai|dev|gov|edu|co)(/.*)?$")) cmd = "https://" + cmd;
            var before = new HashSet<IntPtr>(TopWindows(false)); var fg = Native.GetForegroundWindow();
            try { using (Process.Start(new ProcessStartInfo(cmd) { UseShellExecute = true })) { } }
            catch (Exception e)
            {
                if (!(e is Win32Exception || e is FileNotFoundException)) throw;
                if (cmd.IndexOfAny(new[] { '\\', '/' }) >= 0) throw new StepException("Could not open \"" + target + "\": " + e.Message);
                Press("win", 1, ct); Pause(700, ct); TypeText(target, ct); Pause(1300, ct); Press("enter", 1, ct);   // Start menu search
            }
            for (int i = 0; i < 50; i++)
            {
                Pause(120, ct);
                var fresh = TopWindows(false).Find(h => !before.Contains(h) && Native.Title(h).Length > 0);
                if (fresh != IntPtr.Zero) { ToFront(fresh); Pause(500, ct); return null; }
                if (i > 12 && Native.GetForegroundWindow() != fg) { Pause(300, ct); return null; }
            }
            return "No new window appeared for \"" + target + "\". It may have opened in a window that was already there.";
        }

        public string Do(Dictionary<string, object> s, CancellationToken ct)
        {
            bool given; Point p;
            switch (Json.Str(s, "do"))
            {
                case "click":
                    p = Target(s, true, out given);
                    Click(p, Json.Str(s, "button"), (int)(Json.Num(s, "count") ?? 1), Json.Str(s, "hold"), ct);
                    Pause(120, ct); return null;
                case "move": p = Target(s, true, out given); AvoidPoint(p); MoveTo(p); Pause(150, ct); return null;
                case "type":
                    p = Target(s, false, out given);
                    if (given) { Click(p, "left", 1, null, ct); Pause(100, ct); }
                    if (Json.Bool(s, "clear")) { Press("ctrl+a", 1, ct); Press("delete", 1, ct); }
                    TypeText(Json.Str(s, "text") ?? "", ct);
                    if (Json.Bool(s, "enter")) { Pause(60, ct); Press("enter", 1, ct); }
                    Pause(80, ct); return null;
                case "key": Press(Json.Str(s, "keys"), Math.Max(1, Math.Min((int)(Json.Num(s, "count") ?? 1), 100)), ct); Pause(80, ct); return null;
                case "scroll":
                    p = Target(s, false, out given);
                    if (given) { AvoidPoint(p); MoveTo(p); Pause(20, ct); }
                    int dy = (int)(Json.Num(s, "dy") ?? 0), dx = (int)(Json.Num(s, "dx") ?? 0);
                    for (int i = 0; i < Math.Min(Math.Abs(dy), 50); i++) { Send(Mouse(0x0800, 0, 0, dy > 0 ? -120 : 120)); Pause(15, ct); }
                    for (int i = 0; i < Math.Min(Math.Abs(dx), 50); i++) { Send(Mouse(0x1000, 0, 0, dx > 0 ? 120 : -120)); Pause(15, ct); }
                    Pause(150, ct); return null;
                case "stroke":
                    var pts = new List<Point>();
                    foreach (var q in Json.List(s, "points"))
                    {
                        var xy = new List<double>(); foreach (var v in (System.Collections.IEnumerable)q) xy.Add(Convert.ToDouble(v));
                        if (xy.Count != 2) throw new StepException("Each point needs x and y.");
                        pts.Add(ToScreen(xy[0], xy[1]));
                    }
                    Stroke(pts, ct); return null;
                case "circle":
                    double? cx = Json.Num(s, "x"), cy = Json.Num(s, "y"), r = Json.Num(s, "r");
                    if (!cx.HasValue || !cy.HasValue || !(r > 0)) throw new StepException("A circle needs x, y and r.");
                    var ring = new List<Point>();
                    for (int i = 0; i <= 72; i++) ring.Add(ToScreen(cx.Value + r.Value * Math.Cos(i * Math.PI / 36), cy.Value + r.Value * Math.Sin(i * Math.PI / 36)));
                    Stroke(ring, ct); return null;
                case "open": return Open(Json.Str(s, "target"), ct);
                case "switch":
                    var want = Json.Str(s, "target") ?? "";
                    var w = TopWindows(true).Find(h => want.Length > 0 && Native.Title(h).IndexOf(want, StringComparison.OrdinalIgnoreCase) >= 0);
                    if (w == IntPtr.Zero) throw new StepException("No open window has \"" + want + "\" in its title.");
                    if (!ToFront(w)) throw new StepException("Windows would not switch to that window.");
                    Pause(200, ct); return null;
                case "wait": Pause((int)Math.Max(0, Math.Min(Json.Num(s, "ms") ?? 500, 30000)), ct); return null;
                default: throw new StepException("Unknown step \"" + Json.Str(s, "do") + "\".");
            }
        }
    }
}
