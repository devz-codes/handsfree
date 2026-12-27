using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Handsfree
{
    /// <summary>Labels, scores, circles and arrows drawn over the whole screen. Clicks pass straight through.</summary>
    public class Overlay
    {
        public class Item
        {
            public string Id, Kind = "text", Text = ""; public double X, Y, W, H, X2, Y2, R = 40, Size = 28, Thick = 4;
            public Color Color = Color.White, Back = Color.FromArgb(215, 20, 28, 25); public DateTime Expires = DateTime.MaxValue, Changed = DateTime.UtcNow;
        }
        readonly List<Item> items = new List<Item>(); readonly object gate = new object();
        Rectangle screen; double scale = 1; public Action Changed = delegate { };
        public Rectangle ScreenArea { get { lock (gate) return screen; } }
        public bool Any { get { lock (gate) return items.Count > 0; } }

        static Color Col(string s, Color d)
        {
            if (string.IsNullOrWhiteSpace(s)) return d;
            if (s.Equals("none", StringComparison.OrdinalIgnoreCase) || s == "transparent") return Color.Transparent;
            try { return ColorTranslator.FromHtml(s.Trim()); } catch (Exception) { throw new StepException("Unknown colour \"" + s + "\". Use a name or #rrggbb."); }
        }
        static void Set(object o, string k, ref double v) { v = Json.Num(o, k) ?? v; }

        static void Fill(Item i, object o)
        {
            i.Kind = Json.Str(o, "kind") ?? i.Kind; i.Text = Json.Str(o, "text") ?? i.Text;
            Set(o, "x", ref i.X); Set(o, "y", ref i.Y); Set(o, "w", ref i.W); Set(o, "h", ref i.H); Set(o, "x2", ref i.X2); Set(o, "y2", ref i.Y2);
            Set(o, "r", ref i.R); Set(o, "size", ref i.Size); Set(o, "thick", ref i.Thick);
            i.Size = Math.Max(8, Math.Min(i.Size, 300)); i.Thick = Math.Max(1, Math.Min(i.Thick, 40));
            i.Color = Col(Json.Str(o, "color"), i.Color); i.Back = Col(Json.Str(o, "background"), i.Back);
            var s = Json.Num(o, "seconds"); if (s > 0) i.Expires = DateTime.UtcNow.AddSeconds(Math.Min(s.Value, 86400));
            i.Changed = DateTime.UtcNow;
        }

        /// <summary>Add items, or change existing ones with the same id. Coordinates match the screen list.</summary>
        public string Apply(object input, Rectangle area, double sc)
        {
            lock (gate)
            {
                if (Json.Bool(input, "clear")) items.Clear();
                if (items.Count == 0) { screen = area; scale = sc; }
                foreach (var r in Json.List(input, "remove")) items.RemoveAll(i => i.Id == Convert.ToString(r));
                foreach (var o in Json.List(input, "items"))
                {
                    var id = Json.Str(o, "id"); if (string.IsNullOrEmpty(id)) throw new StepException("Every overlay item needs an id.");
                    var it = items.Find(i => i.Id == id);
                    if (it == null) { it = new Item { Id = id }; Fill(it, o); items.Add(it); } else Fill(it, o);
                    if (items.Count > 100) throw new StepException("Too many overlay items.");
                }
            }
            Changed(); return Describe();
        }
        /// <summary>Quick change used by the voice and the live watcher.</summary>
        public bool Update(object o)
        {
            lock (gate)
            {
                var it = items.Find(i => i.Id == Json.Str(o, "id")); if (it == null) return false;
                var t = Json.Str(o, "text"); var c = Json.Str(o, "color");
                if ((t == null || t == it.Text) && string.IsNullOrEmpty(c)) return true;
                it.Text = t ?? it.Text; it.Color = Col(c, it.Color); it.Changed = DateTime.UtcNow;
            }
            Changed(); return true;
        }
        public void Clear() { lock (gate) items.Clear(); Changed(); }

        public string Describe()
        {
            lock (gate)
            {
                items.RemoveAll(i => i.Expires < DateTime.UtcNow);
                if (items.Count == 0) return "OVERLAY empty\n";
                var sb = new StringBuilder("OVERLAY ");
                foreach (var i in items) sb.AppendFormat(System.Globalization.CultureInfo.InvariantCulture, "{0}={1} \"{2}\" @{3:0},{4:0}; ", i.Id, i.Kind, i.Text, i.X, i.Y);
                return sb.Append('\n').ToString();
            }
        }

        /// <summary>Draws one frame. Returns true while something is still moving or will expire.</summary>
        public bool Render(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.Clear(Color.Transparent);
            bool more = false;
            lock (gate)
            {
                var now = DateTime.UtcNow; items.RemoveAll(i => i.Expires < now); float k = (float)(1 / scale);
                foreach (var i in items)
                {
                    double age = (now - i.Changed).TotalMilliseconds; float pop = 1;
                    if (age < 360) { more = true; pop = 1 + 0.28f * (float)Math.Sin(Math.PI * age / 360); }
                    if (i.Expires != DateTime.MaxValue) more = true;
                    float x = (float)i.X * k, y = (float)i.Y * k;
                    using (var pen = new Pen(i.Color, (float)i.Thick * k * (i.Kind == "text" ? 1 : pop)) { LineJoin = LineJoin.Round })
                    {
                        if (i.Kind == "circle") { float r = (float)i.R * k; g.DrawEllipse(pen, x - r, y - r, 2 * r, 2 * r); if (i.Text.Length > 0) Label(g, i, x, y + r + (float)i.Size * k, k, 1); }
                        else if (i.Kind == "box") { g.DrawRectangle(pen, x, y, (float)i.W * k, (float)i.H * k); if (i.Text.Length > 0) Label(g, i, x + (float)i.W * k / 2, y - (float)i.Size * k, k, 1); }
                        else if (i.Kind == "arrow" || i.Kind == "line")
                        {
                            if (i.Kind == "arrow") pen.CustomEndCap = new AdjustableArrowCap(4, 4);
                            g.DrawLine(pen, x, y, (float)i.X2 * k, (float)i.Y2 * k); if (i.Text.Length > 0) Label(g, i, x, y - (float)i.Size * k, k, 1);
                        }
                        else Label(g, i, x, y, k, pop);
                    }
                }
            }
            return more;
        }
        static void Label(Graphics g, Item i, float cx, float cy, float k, float pop)
        {
            if (i.Text.Length == 0) return;
            using (var f = new Font("Segoe UI", (float)i.Size * k * pop, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                var m = g.MeasureString(i.Text, f, 4000, sf); float px = f.Size * 0.35f, py = f.Size * 0.12f;
                var r = new RectangleF(cx - m.Width / 2 - px, cy - m.Height / 2 - py, m.Width + 2 * px, m.Height + 2 * py);
                if (i.Back.A > 0) using (var p = Round(r, Math.Min(r.Height / 2, f.Size * 0.45f))) using (var b = new SolidBrush(i.Back)) g.FillPath(b, p);
                else using (var b = new SolidBrush(Color.FromArgb(170, 0, 0, 0))) g.DrawString(i.Text, f, b, new RectangleF(r.X + k * 2, r.Y + k * 2, r.Width, r.Height), sf);
                using (var b = new SolidBrush(i.Color)) g.DrawString(i.Text, f, b, r, sf);
            }
        }
        static GraphicsPath Round(RectangleF r, float d)
        {
            var p = new GraphicsPath(); d = Math.Max(1, d) * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }
    }

    /// <summary>The see-through window that shows the overlay.</summary>
    public class OverlayWindow : Form
    {
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte op, flags, alpha, format; }
        [DllImport("user32.dll", SetLastError = true)] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref Native.POINT pos, ref Native.POINT size, IntPtr src, ref Native.POINT srcPos, int key, ref BLEND b, int flags);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint flags);

        readonly Overlay model; readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 33 };
        public OverlayWindow(Overlay o)
        {
            model = o; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Text = "Handsfree overlay";
            timer.Tick += delegate { Draw(); };
            var h = Handle;   // create it now, on the window thread
            o.Changed = () => { try { BeginInvoke((Action)Draw); } catch (InvalidOperationException) { } };
        }
        protected override CreateParams CreateParams
        {
            get { var p = base.CreateParams; p.ExStyle |= 0x80000 /*layered*/ | 0x20 /*click-through*/ | 0x80 /*no taskbar*/ | 0x8000000 /*never active*/ | 0x8 /*on top*/; return p; }
        }
        protected override bool ShowWithoutActivation { get { return true; } }

        void Draw()
        {
            if (IsDisposed) return;
            if (!model.Any) { timer.Stop(); if (Visible) Hide(); return; }
            var a = model.ScreenArea; if (a.Width < 1) return;
            using (var bmp = new Bitmap(a.Width, a.Height, PixelFormat.Format32bppPArgb))
            {
                bool more; using (var g = Graphics.FromImage(bmp)) more = model.Render(g);
                if (!Visible) Show();
                IntPtr dc = GetDC(IntPtr.Zero), mem = CreateCompatibleDC(dc), hb = bmp.GetHbitmap(Color.FromArgb(0)), old = SelectObject(mem, hb);
                try
                {
                    var pos = new Native.POINT { X = a.X, Y = a.Y }; var size = new Native.POINT { X = a.Width, Y = a.Height }; var zero = new Native.POINT();
                    var b = new BLEND { alpha = 255, format = 1 };
                    UpdateLayeredWindow(Handle, dc, ref pos, ref size, mem, ref zero, 0, ref b, 2);
                }
                finally { SelectObject(mem, old); DeleteObject(hb); DeleteDC(mem); ReleaseDC(IntPtr.Zero, dc); }
                SetWindowPos(Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x1 | 0x2 | 0x10);
                if (more != timer.Enabled) timer.Enabled = more;
            }
        }
    }
}
