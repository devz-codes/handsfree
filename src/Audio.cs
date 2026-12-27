using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace Handsfree
{
    static class Wave
    {
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct FORMAT { public ushort tag, channels; public uint rate, bytesPerSec; public ushort align, bits, size; }
        [StructLayout(LayoutKind.Sequential)] public struct HDR { public IntPtr data; public uint length, recorded; public IntPtr user; public uint flags, loops; public IntPtr next, reserved; }
        [DllImport("winmm.dll")] public static extern int waveInOpen(out IntPtr h, int dev, ref FORMAT f, IntPtr cb, IntPtr inst, uint flags);
        [DllImport("winmm.dll")] public static extern int waveInPrepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] public static extern int waveInUnprepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] public static extern int waveInAddBuffer(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] public static extern int waveInStart(IntPtr h);
        [DllImport("winmm.dll")] public static extern int waveInReset(IntPtr h);
        [DllImport("winmm.dll")] public static extern int waveInClose(IntPtr h);
        [DllImport("winmm.dll")] public static extern int waveOutOpen(out IntPtr h, int dev, ref FORMAT f, IntPtr cb, IntPtr inst, uint flags);
        [DllImport("winmm.dll")] public static extern int waveOutPrepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] public static extern int waveOutUnprepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] public static extern int waveOutWrite(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] public static extern int waveOutReset(IntPtr h);
        [DllImport("winmm.dll")] public static extern int waveOutClose(IntPtr h);
        public static readonly int HdrSize = Marshal.SizeOf(typeof(HDR));
        public const uint Done = 1;
        public static FORMAT Pcm(uint rate) { return new FORMAT { tag = 1, channels = 1, rate = rate, bytesPerSec = rate * 2, align = 2, bits = 16, size = 0 }; }
        public static IntPtr Buffer(int bytes)
        {
            var p = Marshal.AllocHGlobal(HdrSize + bytes);
            Marshal.StructureToPtr(new HDR { data = p + HdrSize, length = (uint)bytes }, p, false);
            return p;
        }
        public static HDR Read(IntPtr p) { return (HDR)Marshal.PtrToStructure(p, typeof(HDR)); }
    }

    /// <summary>16 kHz microphone, delivered in 50 ms pieces.</summary>
    public class Mic
    {
        IntPtr h; Thread t; volatile bool stop;
        public Action<byte[]> OnData = delegate { };
        public void Start()
        {
            if (t != null) return;
            var f = Wave.Pcm(16000);
            int e = Wave.waveInOpen(out h, -1, ref f, IntPtr.Zero, IntPtr.Zero, 0);
            if (e != 0) throw new StepException(e == 2 || e == 6 ? "No microphone was found." : "Windows would not open the microphone (error " + e + "). Check Settings > Privacy & security > Microphone, and let desktop apps use it.");
            stop = false;
            t = new Thread(Loop) { IsBackground = true, Priority = ThreadPriority.AboveNormal }; t.Start();
        }
        void Loop()
        {
            var bufs = new Queue<IntPtr>();
            for (int i = 0; i < 6; i++) { var b = Wave.Buffer(1600); Wave.waveInPrepareHeader(h, b, Wave.HdrSize); Wave.waveInAddBuffer(h, b, Wave.HdrSize); bufs.Enqueue(b); }
            Wave.waveInStart(h);
            while (!stop)
            {
                var hdr = Wave.Read(bufs.Peek());
                if ((hdr.flags & Wave.Done) == 0) { Thread.Sleep(8); continue; }
                var b = bufs.Dequeue();
                var data = new byte[hdr.recorded]; Marshal.Copy(hdr.data, data, 0, data.Length);
                Wave.waveInAddBuffer(h, b, Wave.HdrSize); bufs.Enqueue(b);
                if (data.Length > 0) OnData(data);
            }
            Wave.waveInReset(h);
            foreach (var b in bufs) { Wave.waveInUnprepareHeader(h, b, Wave.HdrSize); Marshal.FreeHGlobal(b); }
            Wave.waveInClose(h);
        }
        public void Stop() { if (t == null) return; stop = true; t.Join(1500); t = null; }
        public static double Level(byte[] pcm)
        {
            double s = 0; int n = pcm.Length / 2;
            for (int i = 0; i < n; i++) { double v = BitConverter.ToInt16(pcm, i * 2) / 32768.0; s += v * v; }
            return n == 0 ? 0 : Math.Sqrt(s / n);
        }
    }

    /// <summary>Plays Gemini's 24 kHz replies.</summary>
    public class Speaker
    {
        IntPtr h; readonly Queue<IntPtr> bufs = new Queue<IntPtr>(); readonly object gate = new object(); DateTime until = DateTime.MinValue;
        public bool Talking { get { return DateTime.UtcNow < until.AddMilliseconds(350); } }
        public void Play(byte[] pcm)
        {
            if (pcm.Length == 0) return;
            lock (gate)
            {
                if (h == IntPtr.Zero) { var f = Wave.Pcm(24000); if (Wave.waveOutOpen(out h, -1, ref f, IntPtr.Zero, IntPtr.Zero, 0) != 0) { h = IntPtr.Zero; return; } }
                while (bufs.Count > 0 && (Wave.Read(bufs.Peek()).flags & Wave.Done) != 0) Free(bufs.Dequeue());
                var b = Wave.Buffer(pcm.Length); Marshal.Copy(pcm, 0, b + Wave.HdrSize, pcm.Length);
                Wave.waveOutPrepareHeader(h, b, Wave.HdrSize); Wave.waveOutWrite(h, b, Wave.HdrSize); bufs.Enqueue(b);
                var now = DateTime.UtcNow; until = (until > now ? until : now).AddSeconds(pcm.Length / 48000.0);
            }
        }
        void Free(IntPtr b) { Wave.waveOutUnprepareHeader(h, b, Wave.HdrSize); Marshal.FreeHGlobal(b); }
        public void Clear() { lock (gate) { if (h == IntPtr.Zero) return; Wave.waveOutReset(h); while (bufs.Count > 0) Free(bufs.Dequeue()); until = DateTime.MinValue; } }
        public void Close() { Clear(); lock (gate) { if (h != IntPtr.Zero) Wave.waveOutClose(h); h = IntPtr.Zero; } }
    }
}
