// Mèo theo chuột - phần CỬA SỔ: cửa sổ trong suốt, đọc chuột, menu ở khay hệ thống.
// App chỉ đọc vị trí con trỏ và nút chuột (và đổi hình con trỏ nếu bật laser). Không đọc bàn phím, không vào mạng.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("Mèo theo chuột")]
[assembly: System.Reflection.AssemblyProduct("Mèo theo chuột")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace MeoTheoChuot
{
    static class Win
    {
        [StructLayout(LayoutKind.Sequential)] public struct PT { public int x, y; public PT(int a, int b) { x = a; y = b; } }
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int l, t, r, b; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLEND { public byte op, flags, alpha, format; }
        [StructLayout(LayoutKind.Sequential)] public struct BMI { public int size, w, h; public short planes, bits; public int comp, img, xp, yp, used, imp, colors; }
        [StructLayout(LayoutKind.Sequential)] public struct RID { public ushort page, usage; public int flags; public IntPtr hwnd; }
        [StructLayout(LayoutKind.Sequential)] public struct CURSOR { public int size, flags; public IntPtr h; public PT p; }
        [StructLayout(LayoutKind.Sequential)] public struct ICONINFO { public bool icon; public int x, y; public IntPtr mask, color; }
        [DllImport("user32")] public static extern IntPtr CreateIconIndirect(ref ICONINFO i);
        [DllImport("gdi32")] public static extern IntPtr CreateBitmap(int w, int h, int planes, int bits, byte[] data);
        [DllImport("user32")] public static extern bool SetSystemCursor(IntPtr h, int id);
        [DllImport("user32")] public static extern bool SystemParametersInfo(int action, int n, IntPtr p, int flags);
        [DllImport("user32")] public static extern bool GetCursorPos(out PT p);
        [DllImport("user32")] public static extern bool GetCursorInfo(ref CURSOR c);
        [DllImport("user32")] public static extern IntPtr LoadCursor(IntPtr h, IntPtr id);
        [DllImport("user32")] public static extern int GetSystemMetrics(int i);
        [DllImport("user32")] public static extern int GetDoubleClickTime();
        [DllImport("user32")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, int flags);
        [DllImport("user32")] public static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32")] public static extern IntPtr SetCapture(IntPtr h);
        [DllImport("user32")] public static extern bool ReleaseCapture();
        [DllImport("user32")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32", SetLastError = true)] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref PT pos, ref Size size, IntPtr src, ref PT from, int key, ref BLEND b, int flags);
        [DllImport("user32", SetLastError = true)] public static extern bool RegisterRawInputDevices(RID[] d, int n, int size);
        [DllImport("user32")] public static extern int GetRawInputData(IntPtr h, int cmd, byte[] data, ref int size, int header);
        [DllImport("user32")] public static extern uint MsgWaitForMultipleObjectsEx(uint n, IntPtr h, uint ms, uint mask, uint flags);
        [DllImport("user32")] public static extern short GetAsyncKeyState(int k);
        [DllImport("user32")] public static extern bool IsZoomed(IntPtr h);
        [DllImport("user32")] public static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32")] public static extern bool DestroyIcon(IntPtr h);
        [DllImport("user32")] public static extern bool SetProcessDpiAwarenessContext(IntPtr v);
        [DllImport("user32")] public static extern bool SetProcessDPIAware();
        [DllImport("user32")] public static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32")] public static extern int GetDeviceCaps(IntPtr dc, int i);
        [DllImport("gdi32")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32")] public static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32")] public static extern IntPtr CreateDIBSection(IntPtr dc, ref BMI b, int use, out IntPtr bits, IntPtr sec, int off);
        [DllImport("gdi32")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32")] public static extern bool DeleteObject(IntPtr o);
        [DllImport("dwmapi")] public static extern int DwmFlush();
        public static readonly IntPtr TOPMOST = new IntPtr(-1);
    }

    /// <summary>Cửa sổ trong suốt theo từng điểm ảnh, luôn nằm trên cùng, không lấy tiêu điểm.</summary>
    class Overlay : NativeWindow
    {
        IntPtr dc, bmp, old, bits; int W, H; bool shown; readonly Canvas c = new Canvas(); public readonly HoaSi artist; public Func<Message, bool> onMessage; public int X, Y;
        public Canvas Paper { get { return c; } }
        public Overlay(bool clickThrough)
        {
            artist = new HoaSi(c); CreateParams p = new CreateParams(); p.Caption = "MeoTheoChuot"; p.Style = unchecked((int)0x80000000); // WS_POPUP
            p.ExStyle = 0x80000 | 0x8 | 0x80 | 0x8000000 | (clickThrough ? 0x20 : 0); // LAYERED, TOPMOST, TOOLWINDOW, NOACTIVATE, TRANSPARENT = chuột bấm xuyên qua
            CreateHandle(p); dc = Win.CreateCompatibleDC(IntPtr.Zero);
        }
        protected override void WndProc(ref Message m) { if (onMessage != null && onMessage(m)) return; base.WndProc(ref m); }
        public void Show(bool on) { if (on == shown) return; shown = on; Win.ShowWindow(Handle, on ? 8 : 0); }
        /// <summary>Đẩy hình vừa vẽ lên màn hình tại (x, y).</summary>
        public void Push(int x, int y)
        {
            if (c.W != W || c.H != H)
            {
                if (bmp != IntPtr.Zero) { Win.SelectObject(dc, old); Win.DeleteObject(bmp); } W = c.W; H = c.H; Win.BMI b = new Win.BMI { size = 40, w = W, h = -H, planes = 1, bits = 32 };
                bmp = Win.CreateDIBSection(dc, ref b, 0, out bits, IntPtr.Zero, 0); old = Win.SelectObject(dc, bmp);
            }
            Marshal.Copy(c.Finish(), 0, bits, W * H); X = x; Y = y; Win.PT pos = new Win.PT(x, y), z = new Win.PT(0, 0); Size s = new Size(W, H); Win.BLEND f = new Win.BLEND { alpha = 255, format = 1 };
            Win.UpdateLayeredWindow(Handle, IntPtr.Zero, ref pos, ref s, dc, ref z, 0, ref f, 2);
        }
        public void Raise() { if (shown) Win.SetWindowPos(Handle, Win.TOPMOST, 0, 0, 0, 0, 0x13); }
        public void Close() { Show(false); if (bmp != IntPtr.Zero) { Win.SelectObject(dc, old); Win.DeleteObject(bmp); } Win.DeleteDC(dc); DestroyHandle(); }
    }

    /// <summary>Đổi con trỏ của Windows thành chấm laser. Không ghi vào registry: tắt laser, thoát app hoặc đăng nhập lại là về con trỏ cũ.</summary>
    static class Laser
    {
        // mũi tên, chữ I, chữ thập, mũi tên lên, bàn tay, trợ giúp. Giữ nguyên con trỏ bận (mèo cần để biết máy đang tải) và con trỏ kéo giãn (cần thấy hướng kéo).
        static readonly int[] Ids = { 32512, 32513, 32515, 32516, 32649, 32651 }; static bool on;
        public static void Set(bool v)
        {
            if (v == on) return; on = v; if (!v) { Win.SystemParametersInfo(0x57, 0, IntPtr.Zero, 0); return; } // SPI_SETCURSORS: nạp lại con trỏ của người dùng
            int n = Math.Max(32, Win.GetSystemMetrics(13)); IntPtr bits; Win.BMI m = new Win.BMI { size = 40, w = n, h = -n, planes = 1, bits = 32 }; Win.ICONINFO i = new Win.ICONINFO { x = n / 2, y = n / 2 };
            i.color = Win.CreateDIBSection(IntPtr.Zero, ref m, 0, out bits, IntPtr.Zero, 0); if (i.color == IntPtr.Zero) return; Marshal.Copy(Dot(n), 0, bits, n * n); i.mask = Win.CreateBitmap(n, n, 1, 1, new byte[(n + 15) / 16 * 2 * n]);
            foreach (int id in Ids) { IntPtr h = Win.CreateIconIndirect(ref i); if (h != IntPtr.Zero) Win.SetSystemCursor(h, id); } // Windows giữ và tự huỷ con trỏ được giao
            Win.DeleteObject(i.mask); Win.DeleteObject(i.color);
        }
        /// <summary>Điểm ảnh ARGB của chấm: lõi trắng hồng, viền đỏ, quầng sáng mờ dần.</summary>
        static int[] Dot(int n)
        {
            int[] p = new int[n * n]; double c = n / 2;
            for (int j = 0; j < p.Length; j++)
            {
                double x = j % n - c, y = j / n - c, r = Math.Sqrt(x * x + y * y) / c, glow = Math.Max(0, 1 - r), a = Math.Max(1 - Meo.Sm(.24, .36, r), .55 * glow * glow), white = 1 - Meo.Sm(.02, .24, r);
                p[j] = Color.FromArgb((int)(255 * a), 255, (int)Meo.L(20, 235, white), (int)Meo.L(30, 235, white)).ToArgb();
            }
            return p;
        }
    }

    /// <summary>Đọc mức âm lượng của Windows để mèo kêu khi bạn chỉnh loa.</summary>
    class Volume
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator { }
        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IEnum { [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IntPtr list); [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IDevice dev); }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDevice { [PreserveSig] int Activate(ref Guid id, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IVol
        {
            [PreserveSig] int RegisterControlChangeNotify(IntPtr p); [PreserveSig] int UnregisterControlChangeNotify(IntPtr p); [PreserveSig] int GetChannelCount(out int n); [PreserveSig] int SetMasterVolumeLevel(float v, IntPtr g);
            [PreserveSig] int SetMasterVolumeLevelScalar(float v, IntPtr g); [PreserveSig] int GetMasterVolumeLevel(out float v); [PreserveSig] int GetMasterVolumeLevelScalar(out float v);
        }
        IVol vol; double reopen; float last = -1;
        /// <summary>true nếu âm lượng vừa đổi.</summary>
        public bool Changed(double now)
        {
            try
            {
                if (vol == null || now > reopen)
                {   // mở lại mỗi 10 giây, phòng khi bạn cắm tai nghe
                    reopen = now + 10; IDevice d; if (((IEnum)new Enumerator()).GetDefaultAudioEndpoint(0, 1, out d) != 0) { vol = null; return false; } Guid id = typeof(IVol).GUID; object o; if (d.Activate(ref id, 1, IntPtr.Zero, out o) != 0) { vol = null; return false; } vol = (IVol)o; float a; vol.GetMasterVolumeLevelScalar(out a); last = a; return false;
                }
                float v; if (vol.GetMasterVolumeLevelScalar(out v) != 0) { vol = null; return false; } bool c = last >= 0 && Math.Abs(v - last) > .004; last = v; return c;
            }
            catch { vol = null; reopen = now + 30; return false; }
        }
    }

    class Settings
    {
        readonly Dictionary<string, string> d = new Dictionary<string, string>(); readonly string path;
        public Settings()
        {   // cạnh file .exe; nếu thư mục không cho ghi thì dùng AppData
            string here = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "cai-dat.ini"), app = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MeoTheoChuot", "cai-dat.ini"); path = here;
            try { using (File.Open(here, FileMode.OpenOrCreate, FileAccess.ReadWrite)) { } } catch { path = app; try { Directory.CreateDirectory(Path.GetDirectoryName(app)); } catch { } }
            try { foreach (string l in File.ReadAllLines(path)) { int i = l.IndexOf('='); if (i > 0) d[l.Substring(0, i).Trim()] = l.Substring(i + 1).Trim(); } } catch { }
        }
        public string Get(string k, string def) { string v; return d.TryGetValue(k, out v) ? v : def; }
        public bool On(string k, bool def) { return Get(k, def ? "1" : "0") == "1"; }
        public void Set(string k, string v) { d[k] = v; try { List<string> o = new List<string>(); foreach (KeyValuePair<string, string> e in d) o.Add(e.Key + "=" + e.Value); File.WriteAllLines(path, o.ToArray()); } catch { } }
    }

    class App
    {
        // khoảng vẽ quanh mèo, tính bằng đơn vị mèo
        const double LEFT = 76, UP = 110, DOWN = 32, YL = 62, YU = 34, YD = 34; const string RUN = @"Software\Microsoft\Windows\CurrentVersion\Run", NAME = "MeoTheoChuot";
        static readonly object[][] Sizes = { new object[] { "Nhỏ", 1.0 }, new object[] { "Vừa", 1.4 }, new object[] { "To", 2.0 }, new object[] { "Rất to", 2.8 } };
        static readonly object[][] Speeds = { new object[] { "Bình thường", 1.0 }, new object[] { "Nhanh", 2.0 }, new object[] { "Rất nhanh", 4.0 }, new object[] { "Bám sát con trỏ", 8.0 } };
        readonly Settings set = new Settings(); readonly Meo cat = new Meo(); readonly Overlay win = new Overlay(true), ball = new Overlay(false); readonly NotifyIcon tray = new NotifyIcon(); readonly ContextMenuStrip menu = new ContextMenuStrip(); readonly Volume volume = new Volume();
        readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew(); Skin skin; int vx, vy, vw, vh; double dpi = 1; bool quit, hidden, covered; IntPtr waitCur, startCur, iconH; readonly bool log;
        double shake, shakeDir, shakeX, wakeX, wakeY, lastClick = -9, clickX, clickY, nextSlow, nextTop, nextMeow, busySince = -1, dragT; Win.PT cur; bool ballFront = true, clicks, wheel;

        public App(bool logging)
        {
            log = logging; IntPtr dc = Win.GetDC(IntPtr.Zero); dpi = Math.Max(1, Win.GetDeviceCaps(dc, 88) / 96.0); Win.ReleaseDC(IntPtr.Zero, dc); waitCur = Win.LoadCursor(IntPtr.Zero, new IntPtr(32514)); startCur = Win.LoadCursor(IntPtr.Zero, new IntPtr(32650));
            skin = Skin.Find(set.Get("meo", "den")); cat.dog = skin.dog; clicks = set.On("vo", true); wheel = set.On("lan", true); cat.yarnOn = set.On("len", false); cat.k = Scale(); cat.speed = Speed(); Laser.Set(set.On("laser", false)); Screens(); Win.GetCursorPos(out cur);
            Point(); cat.Place(Meo.Cl(cat.Tx - 160 * dpi, 60, cat.w - 60), Meo.Cl(cat.Ty + 60, 80, cat.h - 30)); cat.PlaceYarn(cat.w * .5, cat.h * .6); cat.pointer = true;
            win.onMessage = OnRaw; ball.onMessage = OnBall; Win.RID[] r = { new Win.RID { page = 1, usage = 2, flags = 0x100, hwnd = win.Handle } }; Win.RegisterRawInputDevices(r, 1, Marshal.SizeOf(typeof(Win.RID))); // chỉ đăng ký CHUỘT
            BuildMenu(); tray.ContextMenuStrip = menu; SetIcon(); tray.Visible = true; tray.DoubleClick += delegate { hidden = !hidden; };
            if (!set.On("dachao", false)) { set.Set("dachao", "1"); tray.ShowBalloonTip(8000, "Thú cưng đã tới!", "Bấm chuột phải vào mặt thú cưng ở góc phải thanh tác vụ (có thể nằm trong mũi tên ^) để chọn mèo hoặc chó, đổi cỡ hoặc thoát.", ToolTipIcon.None); }
        }
        double Scale() { double s; if (!double.TryParse(set.Get("co", "1.4"), NumberStyles.Float, CultureInfo.InvariantCulture, out s)) s = 1.4; return Meo.Cl(s, .7, 4) * dpi; }
        double Speed() { double s; if (!double.TryParse(set.Get("tocdo", "1"), NumberStyles.Float, CultureInfo.InvariantCulture, out s)) s = 1; return Meo.Cl(s, 1, 8); }
        void Screens()
        {
            int a = Win.GetSystemMetrics(76), b = Win.GetSystemMetrics(77), c = Win.GetSystemMetrics(78), d = Win.GetSystemMetrics(79); if (a == vx && b == vy && c == vw && d == vh) return;
            if (vw > 0) { cat.Place(Meo.Cl(cat.X * cat.k + vx - a, 40, c - 40), Meo.Cl(cat.Y * Meo.SE * cat.k + vy - b, 60, d - 20)); } vx = a; vy = b; vw = c; vh = d; cat.w = c; cat.h = d;
        }
        void Point() { cat.Tx = cur.x - vx; cat.Ty = cur.y - vy; }

        // ---- chuột: nút bấm và bánh xe (đọc thô, không chặn, không làm trễ chuột) ----
        readonly byte[] raw = new byte[128];
        bool OnRaw(Message m)
        {
            if (m.Msg != 0xFF) return false; int head = IntPtr.Size == 8 ? 24 : 16, n = raw.Length; if (Win.GetRawInputData(m.LParam, 0x10000003, raw, ref n, head) <= 0 || raw[0] != 0) return false;
            int f = BitConverter.ToUInt16(raw, head + 4), d = BitConverter.ToInt16(raw, head + 6); if (f == 0) return false; bool swap = Win.GetSystemMetrics(23) != 0; Win.GetCursorPos(out cur);
            if ((f & 1) != 0) Click(swap ? 2 : 0); if ((f & 4) != 0) Click(swap ? 0 : 2); if ((f & 16) != 0) Click(1); if ((f & 0x400) != 0 && d != 0 && wheel && !covered && !hidden && !cat.Asleep) { Log("lăn"); cat.Play("roll"); } return false;
        }
        void Click(int button)
        {
            if (!clicks || hidden || covered || cat.drag || OverBall()) return; if (cat.Asleep) { cat.Wake(); return; } Point(); double now = clock.Elapsed.TotalSeconds;
            if (button == 0) { bool twice = now - lastClick < Win.GetDoubleClickTime() / 1000.0 && Math.Abs(cur.x - clickX) + Math.Abs(cur.y - clickY) < 8 * dpi; lastClick = twice ? -9 : now; clickX = cur.x; clickY = cur.y; if (twice) { Log("nhảy"); cat.Play("jump"); return; } }
            cat.hold = ""; double ang = Math.Atan2(cat.Ty / (cat.k * Meo.SE) - cat.Y, cat.Tx / cat.k - cat.X); string a = button == 0 ? "pawL" : button == 1 ? "both" : "pawR"; Log(a); cat.Play(a, ang);
        }
        void Moved(double dt)
        {   // giống bản web: lắc nhẹ thì cưng nựng, lắc mạnh thì chóng mặt
            shake = Math.Max(0, shake - dt * 3); double x = cur.x - vx, y = cur.y - vy; if (x == cat.Tx && y == cat.Ty) return; if (cat.hold != "" || cat.Asleep) { if (Math.Abs(x - wakeX) + Math.Abs(y - wakeY) < 24 * dpi) return; Log("dậy"); }
            wakeX = x; wakeY = y; cat.Wake(); double d = x - shakeX; if (Math.Abs(d) > 10 * dpi) { double s = Math.Sign(d); if (shakeDir != 0 && s != shakeDir) shake++; shakeDir = s; shakeX = x; }
            if (cat.act == "lick" && Math.Abs(x - cat.X * cat.k) > 60 * cat.k) cat.act = null; if (shake > 9 && cat.act != "dizzy") { shake = 0; Log("chóng mặt"); cat.Play("dizzy"); } else if (shake >= 5.5 && cat.act == null) { Log("cưng"); cat.Play("purr"); } if (!cat.drag) cat.yplay = 0; cat.Tx = x; cat.Ty = y;
        }

        // ---- cuộn len ----
        bool OverBall() { if (!cat.yarnOn) return false; double x = cur.x - vx - cat.yx * cat.k, y = cur.y - vy - cat.yy * Meo.SE * cat.k; return x * x + y * y < 90 * cat.k * cat.k; }
        bool OnBall(Message m)
        {
            if (m.Msg == 0x201) { Win.GetCursorPos(out cur); if (OverBall()) { cat.drag = true; cat.yvx = cat.yvy = 0; cat.yplay = 5; cat.hold = ""; dragT = clock.Elapsed.TotalSeconds; Win.SetCapture(ball.Handle); Log("cầm len"); } return true; }
            if (m.Msg == 0x202) { Drop(); return true; } return false;
        }
        void Drop() { if (!cat.drag) return; cat.drag = false; Win.ReleaseCapture(); Log("thả len"); }
        void Drag()
        {
            if (Win.GetAsyncKeyState(Win.GetSystemMetrics(23) != 0 ? 2 : 1) >= 0) { Drop(); return; } // nút chuột đã nhả
            double now = clock.Elapsed.TotalSeconds, dt = Math.Max(.008, now - dragT), a = (cur.x - vx) / cat.k, b = (cur.y - vy) / (cat.k * Meo.SE); dragT = now; cat.yvx = Meo.L(cat.yvx, (a - cat.yx) / dt, .4); cat.yvy = Meo.L(cat.yvy, (b - cat.yy) / dt, .4); cat.yvx = Meo.Cl(cat.yvx, -900, 900); cat.yvy = Meo.Cl(cat.yvy, -900, 900); cat.yx = a; cat.yy = b; cat.yplay = 5; cat.Tx = cur.x - vx; cat.Ty = cur.y - vy;
        }

        // ---- việc kiểm tra thưa: màn hình, toàn màn hình, âm lượng, máy bận ----
        void Slow(double now)
        {
            nextSlow = now + .25; Screens(); covered = set.On("an", true) && Fullscreen();
            if (set.On("keu", true) && volume.Changed(now) && now > nextMeow && !covered && !hidden && !cat.Asleep) { nextMeow = now + 1.5; Log("kêu"); cat.Play("meow"); }
            Win.CURSOR c = new Win.CURSOR { size = Marshal.SizeOf(typeof(Win.CURSOR)) }; bool busy = Win.GetCursorInfo(ref c) && c.h != IntPtr.Zero && (c.h == waitCur || c.h == startCur); if (!busy) busySince = -1; else if (busySince < 0) busySince = now; else if (now - busySince > .6 && cat.act == null && !cat.Asleep) cat.Play("load");
            if (now > nextTop) { nextTop = now + 1; if (ballFront) { win.Raise(); ball.Raise(); } else { ball.Raise(); win.Raise(); } }
        }
        static bool Fullscreen()
        {
            IntPtr h = Win.GetForegroundWindow(); Win.RECT r; if (h == IntPtr.Zero || !Win.GetWindowRect(h, out r)) return false; StringBuilder s = new StringBuilder(64); Win.GetClassName(h, s, 64); string n = s.ToString(); if (n == "Progman" || n == "WorkerW" || n.StartsWith("Shell_") || n == "#32769" || n.StartsWith("Xaml") || n == "MultitaskingViewFrame" || n == "ForegroundStaging" || n == "Windows.UI.Core.CoreWindow") return false;
            if (Win.IsZoomed(h) && (Win.GetWindowLong(h, -16) & 0xC40000) != 0) return false; // chỉ phóng to, chưa phải toàn màn hình
            Rectangle b = Screen.FromHandle(h).Bounds; return r.l <= b.Left && r.t <= b.Top && r.r >= b.Right && r.b >= b.Bottom;
        }

        // ---- vòng lặp chính ----
        public void Run(double limit)
        {
            double last = 0; int frames = 0; double drawMs = 0;
            while (!quit && (limit <= 0 || clock.Elapsed.TotalSeconds < limit))
            {
                Application.DoEvents(); double now = clock.Elapsed.TotalSeconds, dt = now - last; bool off = hidden || covered, calm = cat.Calm; double every = off ? .2 : cat.p(J.lie) > .97 ? .066 : calm ? .04 : .012;
                if (dt < every) { if (!off && !calm) { double t = clock.Elapsed.TotalMilliseconds; if (Win.DwmFlush() != 0 || clock.Elapsed.TotalMilliseconds - t < .5) Thread.Sleep(2); } else Win.MsgWaitForMultipleObjectsEx(0, IntPtr.Zero, (uint)Math.Max(1, (every - dt) * 1000), 0x4FF, 4); if (!off) { Win.PT o = cur; Win.GetCursorPos(out cur); if (o.x != cur.x || o.y != cur.y) Moved(0); } continue; }
                last = now; if (now > nextSlow) Slow(now); Win.GetCursorPos(out cur); if (cat.drag) Drag(); else Moved(dt); win.Show(!off); ball.Show(!off && cat.yarnOn); if (off) continue;
                double t0 = clock.Elapsed.TotalMilliseconds; cat.Tick(Math.Min(.05, dt)); Paint(); drawMs += clock.Elapsed.TotalMilliseconds - t0; frames++;
            }
            if (log) Console.WriteLine("khung hinh " + frames + ", TB ve " + (drawMs / Math.Max(1, frames)).ToString("0.00", CultureInfo.InvariantCulture) + " ms, FPS " + (frames / Math.Max(.01, last)).ToString("0"));
            tray.Visible = false; tray.Dispose(); win.Close(); ball.Close(); if (iconH != IntPtr.Zero) Win.DestroyIcon(iconH);
        }
        void Paint()
        {
            double k = cat.k, sx = cat.X * k, sy = cat.Y * Meo.SE * k; int px = (int)Math.Floor(sx - LEFT * k), py = (int)Math.Floor(sy - UP * k); win.Paper.Setup((int)(2 * LEFT * k), (int)((UP + DOWN) * k), k, (sx - px) / k, (sy - py) / k);
            win.artist.Draw(cat, skin, set.On("viensang", false)); win.Push(vx + px, vy + py); if (!cat.yarnOn) return;
            sx = cat.yx * k; sy = cat.yy * Meo.SE * k; px = (int)Math.Floor(sx - YL * k); py = (int)Math.Floor(sy - YU * k); ball.Paper.Setup((int)(2 * YL * k), (int)((YU + YD) * k), k, (sx - px) / k, (sy - py) / k); ball.artist.Yarn(cat); ball.Push(vx + px, vy + py);
            bool front = cat.yy + 4 > cat.Y; if (front != ballFront) { ballFront = front; nextTop = 0; }
        }

        // ---- menu khay hệ thống ----
        ToolStripMenuItem Item(string text, EventHandler f) { return new ToolStripMenuItem(text, null, f); }
        ToolStripMenuItem Toggle(string text, string key, bool def, Action<bool> f) { ToolStripMenuItem i = new ToolStripMenuItem(text); i.Checked = set.On(key, def); i.Click += delegate { i.Checked = !i.Checked; set.Set(key, i.Checked ? "1" : "0"); if (f != null) f(i.Checked); }; return i; }
        void Pick(ToolStripMenuItem group, ToolStripMenuItem on) { foreach (ToolStripMenuItem i in group.DropDownItems) i.Checked = i == on; }
        void BuildMenu()
        {
            ToolStripMenuItem cats = Item("Chọn thú", null), size = Item("Kích thước", null), speed = Item("Tốc độ đuổi", null), acts = Item("Động tác", null), opt = Item("Tuỳ chọn", null);
            foreach (Skin s in Skin.All) { Skin k = s; ToolStripMenuItem i = null; i = Item(k.name, delegate { skin = k; cat.dog = k.dog; set.Set("meo", k.id); Pick(cats, i); SetIcon(); }); i.Checked = k == skin; cats.DropDownItems.Add(i); }
            foreach (object[] z in Sizes) { double v = (double)z[1]; ToolStripMenuItem i = null; i = Item((string)z[0], delegate { set.Set("co", v.ToString(CultureInfo.InvariantCulture)); cat.Resize(Scale()); Pick(size, i); }); i.Checked = Math.Abs(v * dpi - cat.k) < .01; size.DropDownItems.Add(i); }
            foreach (object[] z in Speeds) { double v = (double)z[1]; ToolStripMenuItem i = null; i = Item((string)z[0], delegate { set.Set("tocdo", v.ToString(CultureInfo.InvariantCulture)); cat.speed = v; Pick(speed, i); }); i.Checked = Math.Abs(v - cat.speed) < .01; speed.DropDownItems.Add(i); }
            foreach (Act a in Meo.Acts) { string id = a.id; acts.DropDownItems.Add(Item(a.name, delegate { wakeX = cat.Tx = cur.x - vx; wakeY = cat.Ty = cur.y - vy; cat.Play(id); })); }
            opt.DropDownItems.Add(Toggle("Vỗ khi bấm chuột", "vo", true, on => clicks = on)); opt.DropDownItems.Add(Toggle("Lăn khi cuộn chuột", "lan", true, on => wheel = on)); opt.DropDownItems.Add(Toggle("Kêu khi đổi âm lượng", "keu", true, null)); opt.DropDownItems.Add(Toggle("Tự ẩn khi có app toàn màn hình", "an", true, null)); opt.DropDownItems.Add(Toggle("Viền sáng (hợp nền tối)", "viensang", false, null));
            ToolStripMenuItem auto = Item("Khởi động cùng Windows", null); auto.Checked = AutoStart(null); auto.Click += delegate { auto.Checked = AutoStart(!auto.Checked); }; opt.DropDownItems.Add(auto);
            ToolStripMenuItem hide = Item("Tạm ẩn thú", delegate { hidden = !hidden; }); menu.Opening += delegate { hide.Checked = hidden; };
            menu.Items.AddRange(new ToolStripItem[] { cats, size, speed, acts, Toggle("Con trỏ thành chấm laser", "laser", false, Laser.Set), Toggle("Cuộn len để chơi", "len", false, on => { cat.yarnOn = on; cat.drag = false; if (on) cat.PlaceYarn(Meo.Cl(cat.X * cat.k + 90 * cat.k, 40, cat.w - 40), Meo.Cl(cat.Y * Meo.SE * cat.k, 60, cat.h - 60)); }), opt, new ToolStripSeparator(), hide, Item("Thoát", delegate { quit = true; }) });
        }
        /// <summary>null = chỉ xem; true/false = bật/tắt. Chỉ ghi vào mục khởi động của riêng tài khoản bạn.</summary>
        static bool AutoStart(bool? on)
        {
            try { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RUN)) { string me = "\"" + Application.ExecutablePath + "\""; if (on == true) k.SetValue(NAME, me); else if (on == false) k.DeleteValue(NAME, false); return string.Equals(k.GetValue(NAME) as string, me, StringComparison.OrdinalIgnoreCase); } } catch { return false; }
        }
        void SetIcon()
        {
            tray.Text = skin.dog ? "Chó theo chuột" : "Mèo theo chuột"; using (Bitmap b = Face(skin, 32)) { IntPtr h = b.GetHicon(); tray.Icon = Icon.FromHandle(h); if (iconH != IntPtr.Zero) Win.DestroyIcon(iconH); iconH = h; }
        }
        /// <summary>Vẽ mặt mèo làm biểu tượng.</summary>
        public static Bitmap Face(Skin s, int n)
        {
            Meo m = new Meo(); m.dog = s.dog; m.random = () => .7; m.w = m.h = 900; m.k = 1; m.Tx = 450; m.Ty = 450; m.Place(450, 450); m.Play("sit"); m.yaw = m.yh.x = Math.PI / 2 - .25; for (int i = 0; i < 100; i++) { m.yaw = Math.PI / 2 - .25; m.Tick(1 / 60.0); }
            double k = n / 49.0; Canvas c = new Canvas(); HoaSi h = new HoaSi(c); c.Setup(n, n, k, 23, 56.5); h.Draw(m, s, false); int[] p = c.Finish(); Bitmap b = new Bitmap(n, n, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            for (int i = 0; i < p.Length; i++) { int a = p[i] >> 24 & 255; if (a == 0) continue; int r = Math.Min(255, (p[i] >> 16 & 255) * 255 / a), g = Math.Min(255, (p[i] >> 8 & 255) * 255 / a), bl = Math.Min(255, (p[i] & 255) * 255 / a); b.SetPixel(i % n, i / n, Color.FromArgb(a, r, g, bl)); } return b;
        }
        void Log(string s) { if (log) Console.WriteLine(clock.Elapsed.TotalSeconds.ToString("0.00", CultureInfo.InvariantCulture) + " " + s + " meo=(" + (int)(cat.X * cat.k) + "," + (int)(cat.Y * Meo.SE * cat.k) + ") chuot=(" + cur.x + "," + cur.y + ")"); }

        [STAThread]
        static void Main(string[] args)
        {
            bool first; using (Mutex one = new Mutex(true, "MeoTheoChuot.MotConThoi", out first))
            {
                if (!first) { MessageBox.Show("App đang chạy rồi. Tìm biểu tượng mặt mèo hoặc chó ở góc phải thanh tác vụ nhé.", "Mèo theo chuột"); return; }
                try { if (!Win.SetProcessDpiAwarenessContext(new IntPtr(-4))) Win.SetProcessDPIAware(); } catch { try { Win.SetProcessDPIAware(); } catch { } }
                Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); double limit = 0; bool log = args.Length > 1 && args[0] == "--thu" && double.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out limit);
                AppDomain.CurrentDomain.UnhandledException += delegate { Laser.Set(false); }; // app lỗi cũng phải trả lại con trỏ
                try { new App(log).Run(limit); } finally { Laser.Set(false); }
            }
        }
    }
}
