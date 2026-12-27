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

                    overlay.Clear();
                    var home = Path.Combine(Path.GetTempPath(), "handsfree-smoke-" + Guid.NewGuid().ToString("N")); var panels = new Panels(home);
                    panels.ShowWindow = (u, t, w, h, p) => Panels.OpenInEdge(u, t, w, h, p, Screen.PrimaryScreen.WorkingArea, Path.Combine(home, "edge"));
                    var said = panels.Tool(Json.Obj("op", "open", "name", "focus-timer", "title", "Focus timer"), no);
                    Check("a panel opens in Edge without script errors", said.StartsWith("Panel is open") && !said.Contains("ERRORS")); Console.WriteLine("      " + said);
                    var move = panels.Action(null, "start", ""); Check("the panel answers a spoken request", move == "Started"); Console.WriteLine("      " + move);
                    Thread.Sleep(1500); File.WriteAllBytes("dist\\smoke-panel.jpg", d.Screenshot());
                    panels.Tool(Json.Obj("op", "close", "name", "focus-timer"), no); Thread.Sleep(700);

                    using (var app = System.Diagnostics.Process.Start("dist\\Handsfree.exe"))
                    {
                        Thread.Sleep(6000); bool main = false, settings = false;
                        Native.EnumWindows((h, l) => { if (Native.Pid(h) == app.Id && Native.IsWindowVisible(h)) { if (Native.Title(h) == "Handsfree") main = true; if (Native.Title(h) == "Handsfree settings") settings = true; } return true; }, IntPtr.Zero);
                        Check("the app opens and asks for keys", main && settings && !app.HasExited);
                        File.WriteAllBytes("dist\\smoke-app.jpg", d.Screenshot()); if (!app.HasExited) app.Kill();
                    }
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
