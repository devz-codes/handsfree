// Needs a real Windows desktop. Opens Notepad, types into it, reads it back and draws over it.
using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace Handsfree
{
    static class Smoke
    {
        static int failed;
        static void Check(string what, bool ok) { if (!ok) failed++; Console.WriteLine((ok ? "PASS  " : "FAIL  ") + what); }

        [STAThread]
        static int Main()
        {
            Native.SetProcessDpiAwarenessContext((IntPtr)(-4));
            var overlay = new Overlay(); var form = new OverlayWindow(overlay); var no = CancellationToken.None; string list = "";
            var work = new Thread(() =>
            {
                try
                {
                    var d = new WindowsDesktop();
                    d.Do(Json.Obj("do", "open", "target", "notepad"), no);
                    list = d.Read(); Check("Notepad opens in front", list.IndexOf("notepad", StringComparison.OrdinalIgnoreCase) >= 0);
                    Check("Windows lists what is on screen", list.Contains("[1] "));
                    d.Do(Json.Obj("do", "type", "text", "hello from handsfree"), no); Thread.Sleep(500);
                    list = d.Read(); Check("typed text can be read back", list.Contains("hello from handsfree"));
                    var shot = d.Screenshot(); File.WriteAllBytes("dist\\smoke-before.jpg", shot); Check("screenshot", shot.Length > 5000);
                    overlay.Apply(Json.Read("{\"items\":[{\"id\":\"s\",\"text\":\"1 - 0\",\"x\":300,\"y\":200,\"size\":80,\"color\":\"#ffd24a\"}]}"), d.View, d.ViewScale); Thread.Sleep(900);
                    var after = d.Screenshot(); File.WriteAllBytes("dist\\smoke-after.jpg", after);
                    using (var b = new Bitmap(new MemoryStream(after)))
                    {
                        int gold = 0; for (int x = 150; x < 450; x += 2) for (int y = 130; y < 270; y += 2) { var c = b.GetPixel(x, y); if (c.R > 220 && c.G > 170 && c.B < 130) gold++; }
                        Check("the overlay shows on screen", gold > 100);
                    }
                    Cursor.Position = new Point(5, 5); d.Do(Json.Obj("do", "move", "x", 200, "y", 150), no); var at = Cursor.Position;
                    Check("the mouse lands where it should", Math.Abs((at.X - d.View.X) * d.ViewScale - 200) < 2 && Math.Abs((at.Y - d.View.Y) * d.ViewScale - 150) < 2);
                }
                catch (Exception e) { failed++; Console.WriteLine("FAIL  " + e); }
                if (failed > 0) Console.WriteLine("\nLast screen list:\n" + list);
                form.BeginInvoke((Action)Application.ExitThread);
            }) { IsBackground = true };
            work.Start(); Application.Run();
            return failed == 0 ? 0 : 1;
        }
    }
}
