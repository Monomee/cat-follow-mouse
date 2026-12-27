// Mèo theo chuột - phần VẼ. Không dùng ảnh: mèo là các hình tròn hoà vào nhau bằng trường khoảng cách.
// Mọi thứ vẽ vào mảng điểm ảnh rồi đẩy thẳng lên cửa sổ trong suốt.
using System;
using System.Collections.Generic;

namespace MeoTheoChuot
{
    struct Rgba
    {
        public float r, g, b, a;
        public Rgba(double R, double G, double Bl, double A) { r = (float)(R / 255); g = (float)(G / 255); b = (float)(Bl / 255); a = (float)A; }
        public static Rgba Hex(int c) { return new Rgba(c >> 16 & 255, c >> 8 & 255, c & 255, 1); }
        public static Rgba Mix(Rgba x, Rgba y, double t) { float k = (float)t; return new Rgba { r = x.r + (y.r - x.r) * k, g = x.g + (y.g - x.g) * k, b = x.b + (y.b - x.b) * k, a = x.a + (y.a - x.a) * k }; }
        public Rgba Alpha(double k) { return new Rgba { r = r, g = g, b = b, a = (float)(a * k) }; }
    }
    /// <summary>Một bộ lông. Thêm mèo mới: thêm một mục vào Skin.All.</summary>
    class Skin
    {
        public string id, name; public bool flat = true, mask, earIn, stripes, dog; public double fat = 1.1;
        public Rgba cream, earTip; public double legA = .3, legB = .85, tailA = .08, tailB = .62; // cream, earTip: chỉ dùng cho chó; A..B: đoạn chuyển màu trên chân, đuôi
        public Rgba body, mid, tip, far, stripe, outline, halo, soft, shade, lite, ear, nose, eyeRim, eyeRing, lid, dizzy;
        static Skin Make(string id, string name, int body, int mid, int tip, int far, int outline, int halo, Rgba soft, int ring, int lid, int diz)
        { return new Skin { id = id, name = name, body = Rgba.Hex(body), mid = Rgba.Hex(mid), tip = Rgba.Hex(tip), far = Rgba.Hex(far), outline = Rgba.Hex(outline), halo = Rgba.Hex(halo), soft = soft, eyeRing = Rgba.Hex(ring), lid = Rgba.Hex(lid), dizzy = Rgba.Hex(diz) }; }
        public static readonly Skin[] All = Build();
        static Skin[] Build()
        {
            Skin den = Make("den", "Mèo đen", 0x1e1c26, 0x1e1c26, 0x1e1c26, 0x1e1c26, 0x777ba8, 0xb4b9ea, new Rgba(0, 0, 0, .2), 0xf5b731, 0xf5b731, 0xffd879); den.fat = 1.12;
            Skin muop = Make("muop", "Mèo mướp", 0xbea07e, 0xbea07e, 0xbea07e, 0x846850, 0x4b372b, 0xecd2b2, new Rgba(66, 42, 26, .09), 0xd6ef7d, 0x3a281e, 0xeef8c4); muop.fat = 1.08; muop.stripes = true; muop.stripe = Rgba.Hex(0x684e3a);
            Skin trang = Make("trang", "Mèo trắng", 0xfcfcfe, 0xfcfcfe, 0xfcfcfe, 0xdee2ee, 0x7e859c, 0xa9b3d2, new Rgba(84, 96, 140, .07), 0x5db4f2, 0x4a5068, 0xcfe8fb); trang.earIn = true; trang.ear = Rgba.Hex(0xf7b9c0);
            Skin xiem = Make("xiem", "Mèo Xiêm", 0xfcefdb, 0xd6b292, 0x68463c, 0x603e46, 0x3b2521, 0xf3dfc6, new Rgba(122, 70, 58, .085), 0xffffff, 0x24130f, 0xfff7ea);
            xiem.fat = 1; xiem.flat = false; xiem.mask = true; xiem.earIn = true; xiem.ear = Rgba.Hex(0xd99a8c); xiem.nose = Rgba.Hex(0x24130f); xiem.eyeRim = Rgba.Hex(0x9a6e5c); xiem.shade = new Rgba(128, 72, 70, .17); xiem.lite = new Rgba(255, 255, 255, .3);
            // chó Shiba: lông vàng cam, mõm - má - ngực - bụng - bàn chân màu kem
            Skin shiba = Make("shiba", "Chó Shiba", 0xe5a55c, 0xfff0d8, 0xfff0d8, 0xb06f36, 0x7b4522, 0xffdfae, new Rgba(104, 56, 22, .085), 0xfffaf0, 0x3b2216, 0xfff3dc); shiba.dog = true; shiba.fat = 1.14; shiba.cream = Rgba.Hex(0xfff0d8); shiba.earTip = Rgba.Hex(0xcb8440);
            shiba.earIn = true; shiba.ear = Rgba.Hex(0xf7cdb0); shiba.nose = Rgba.Hex(0x2b1b18); shiba.legA = .46; shiba.legB = .8; shiba.tailA = .5; shiba.tailB = .98;
            return new[] { den, muop, trang, xiem, shiba };
        }
        public static Skin Find(string id) { foreach (Skin s in All) if (s.id == id) return s; return All[0]; }
    }

    /// <summary>Bảng vẽ có khử răng cưa. Đơn vị vào là "đơn vị mèo"; s = pixel mỗi đơn vị, (ox, oy) = gốc.</summary>
    class Canvas
    {
        readonly List<float[]> spare = new List<float[]>(); int rented;
        /// <summary>Mượn một lớp điểm ảnh trống; tự trả lại ở khung hình sau.</summary>
        public float[] Rent() { if (rented == spare.Count) spare.Add(new float[W * H]); else if (spare[rented].Length != W * H) spare[rented] = new float[W * H]; else Array.Clear(spare[rented], 0, W * H); return spare[rented++]; }
        public int W, H; public double s, ox, oy; public float[] px; public int[] outp;
        public void Setup(int w, int h, double scale, double orgX, double orgY)
        {
            rented = 0; s = scale; ox = orgX; oy = orgY; if (w != W || h != H) { W = w; H = h; px = new float[w * h * 4]; outp = new int[w * h]; } else Array.Clear(px, 0, px.Length);
        }
        public void Blend(int i, Rgba c, double cov)
        {
            float a = (float)(c.a * cov); if (a <= .0005f) return; if (a > 1) a = 1; float k = 1 - a; i *= 4; float[] p = px;
            p[i] = p[i] * k + c.r * a; p[i + 1] = p[i + 1] * k + c.g * a; p[i + 2] = p[i + 2] * k + c.b * a; p[i + 3] = p[i + 3] * k + a;
        }
        /// <summary>Xuất ra ARGB nhân sẵn alpha, đúng kiểu cửa sổ trong suốt của Windows cần.</summary>
        public int[] Finish()
        {
            for (int i = 0, j = 0; i < outp.Length; i++, j += 4) { float a = px[j + 3]; if (a <= .002f) { outp[i] = 0; continue; } outp[i] = (int)(a * 255 + .5f) << 24 | (int)(px[j] * 255 + .5f) << 16 | (int)(px[j + 1] * 255 + .5f) << 8 | (int)(px[j + 2] * 255 + .5f); }
            return outp;
        }
        public double UX(int i) { return (i + .5) / s - ox; }
        public double UY(int j) { return (j + .5) / s - oy; }
        public bool Box(double x, double y, double rx, double ry, out int a, out int b, out int c, out int d)
        {
            a = Math.Max(0, (int)Math.Floor((x - rx + ox) * s - 1)); b = Math.Min(W - 1, (int)Math.Ceiling((x + rx + ox) * s + 1)); c = Math.Max(0, (int)Math.Floor((y - ry + oy) * s - 1)); d = Math.Min(H - 1, (int)Math.Ceiling((y + ry + oy) * s + 1)); return a <= b && c <= d;
        }
        public void Disc(double x, double y, double r, Rgba col, Field clip)
        {
            if (r <= 0) return; int a, b, c, d; if (!Box(x, y, r, r, out a, out b, out c, out d)) return; double hi = (r + .5 / s) * (r + .5 / s), lo = r > .5 / s ? (r - .5 / s) * (r - .5 / s) : -1;
            for (int j = c; j <= d; j++) { double dy = UY(j) - y; for (int i = a; i <= b; i++) { double dx = UX(i) - x, q = dx * dx + dy * dy; if (q >= hi) continue; double cov = q <= lo ? 1 : Math.Min(1, .5 - (Math.Sqrt(q) - r) * s); if (clip != null) { cov *= clip.Cov(i, j, 0); if (cov <= 0) continue; } Blend(j * W + i, col, cov); } }
        }
        /// <summary>Hình tròn bán kính r qua ma trận 2x2 (thành elip).</summary>
        public void Ellipse(double x, double y, double m0, double m1, double m2, double m3, double r, Rgba col, Field clip) { Ellipse(x, y, m0, m1, m2, m3, r, col, clip, null); }
        public void Ellipse(double x, double y, double m0, double m1, double m2, double m3, double r, Rgba col, Field clip, Func<double, Rgba> grad)
        {
            double det = m0 * m3 - m1 * m2; if (Math.Abs(det) < 1e-6 || r <= 0) return; double i0 = m3 / det, i1 = -m1 / det, i2 = -m2 / det, i3 = m0 / det; int a, b, c, d;
            if (!Box(x, y, r * Math.Sqrt(m0 * m0 + m1 * m1), r * Math.Sqrt(m2 * m2 + m3 * m3), out a, out b, out c, out d)) return;
            for (int j = c; j <= d; j++) for (int i = a; i <= b; i++)
                {
                    double dx = UX(i) - x, dy = UY(j) - y, u = i0 * dx + i1 * dy, v = i2 * dx + i3 * dy, l = Math.Sqrt(u * u + v * v), cov;
                    if (grad != null) { if (l >= r) continue; cov = 1; col = grad(l / r); }
                    else { if (l < 1e-6) cov = 1; else { double gx = (u * i0 + v * i2) / l, gy = (u * i1 + v * i3) / l; cov = Meo.Cl(.5 - (l - r) / Math.Sqrt(gx * gx + gy * gy) * s, 0, 1); } if (cov <= 0) continue; }
                    if (clip != null) cov *= clip.Cov(i, j, 0); Blend(j * W + i, col, cov);
                }
        }
        static double SegDist(double px, double py, double[] q, int i, int k) { double ax = q[i], ay = q[i + 1], bx = q[k] - ax, by = q[k + 1] - ay, l = bx * bx + by * by, t = l > 0 ? Meo.Cl(((px - ax) * bx + (py - ay) * by) / l, 0, 1) : 0, dx = px - ax - bx * t, dy = py - ay - by * t; return Math.Sqrt(dx * dx + dy * dy); }
        /// <summary>Vẽ nét (fill=false) hoặc tô đa giác (fill=true, nở thêm w). pts = x0,y0,x1,y1...</summary>
        public void Poly(double[] pts, bool fill, double w, Rgba col, Field clip)
        {
            double x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9; for (int i = 0; i < pts.Length; i += 2) { x0 = Math.Min(x0, pts[i]); x1 = Math.Max(x1, pts[i]); y0 = Math.Min(y0, pts[i + 1]); y1 = Math.Max(y1, pts[i + 1]); }
            double hw = fill ? w : w / 2; int a, b, c, d, n = pts.Length; if (!Box((x0 + x1) / 2, (y0 + y1) / 2, (x1 - x0) / 2 + hw, (y1 - y0) / 2 + hw, out a, out b, out c, out d)) return;
            for (int j = c; j <= d; j++) for (int i = a; i <= b; i++)
                {
                    double x = UX(i), y = UY(j), m = 1e9; bool inside = false; if (n == 2) m = SegDist(x, y, pts, 0, 0);
                    for (int e = 0; e < n - (fill ? 0 : 2); e += 2) { int f = (e + 2) % n; m = Math.Min(m, SegDist(x, y, pts, e, f)); if (fill && pts[e + 1] > y != pts[f + 1] > y && x < (pts[f] - pts[e]) * (y - pts[e + 1]) / (pts[f + 1] - pts[e + 1]) + pts[e]) inside = !inside; }
                    double cov = Meo.Cl(.5 - ((inside ? -m : m) - hw) * s, 0, 1); if (cov <= 0) continue; if (clip != null) cov *= clip.Cov(i, j, 0); Blend(j * W + i, col, cov);
                }
        }
    }

    /// <summary>Trường khoảng cách: giá trị âm là bên trong khối, dương là bên ngoài.</summary>
    class Field
    {
        readonly Canvas c; public float[] f; static float[] tmp; readonly int m, nx, ny; public int x0, x1, y0, y1; // khung có dữ liệu (theo nút lưới)
        const float FAR = 50;
        public Field(Canvas cv, float[] store)
        {   // lưới trùng tâm pixel; mèo to thì thưa lưới rồi nội suy cho nhẹ máy
            c = cv; m = Step(cv.s); nx = Nx(cv); ny = Ny(cv); f = store; x0 = nx; y0 = ny; x1 = y1 = -1; for (int i = 0; i < f.Length; i++) f[i] = FAR; if (tmp == null || tmp.Length < nx * ny) tmp = new float[nx * ny];
        }
        static int Step(double s) { return Math.Max(1, (int)Math.Floor(s / 1.25)); }
        static int Nx(Canvas c) { return c.W / Step(c.s) + 2; }
        static int Ny(Canvas c) { return c.H / Step(c.s) + 2; }
        public static int Size(Canvas c) { return Nx(c) * Ny(c); }
        static float SMin(float a, float b, float k) { float h = k - Math.Abs(a - b); return h > 0 ? Math.Min(a, b) - h * h / (4 * k) : Math.Min(a, b); }
        /// <summary>Thêm một bộ phận gồm nhiều hình tròn; k = độ mềm chỗ nối.</summary>
        public Field Add(IList<B> bs, double soft)
        {
            const double M = 6; double q = c.s / m, o = .5 / c.s; int i0 = nx, i1 = -1, j0 = ny, j1 = -1; int n = bs.Count;
            for (int e = 0; e < n; e++) { B b = bs[e]; i0 = Math.Min(i0, Math.Max(0, (int)Math.Floor((b.x - b.r - M + c.ox - o) * q))); i1 = Math.Max(i1, Math.Min(nx - 1, (int)Math.Ceiling((b.x + b.r + M + c.ox - o) * q))); j0 = Math.Min(j0, Math.Max(0, (int)Math.Floor((b.y - b.r - M + c.oy - o) * q))); j1 = Math.Max(j1, Math.Min(ny - 1, (int)Math.Ceiling((b.y + b.r + M + c.oy - o) * q))); }
            if (i1 < i0 || j1 < j0) return this; for (int j = j0; j <= j1; j++) for (int i = i0, z = j * nx + i0; i <= i1; i++, z++) tmp[z] = FAR; double st = m / c.s;
            for (int e = 0; e < n; e++)
            {
                B b = bs[e]; int a = Math.Max(0, (int)Math.Floor((b.x - b.r - M + c.ox - o) * q)), d = Math.Min(nx - 1, (int)Math.Ceiling((b.x + b.r + M + c.ox - o) * q)), g = Math.Max(0, (int)Math.Floor((b.y - b.r - M + c.oy - o) * q)), h = Math.Min(ny - 1, (int)Math.Ceiling((b.y + b.r + M + c.oy - o) * q));
                for (int j = g; j <= h; j++) { float dy = (float)(j * st + o - c.oy - b.y), dx = (float)(a * st + o - c.ox - b.x), fs = (float)st, r = (float)b.r; dy *= dy; float far = r + 6, hw = far * far - dy; if (hw <= 0) continue; hw = (float)Math.Sqrt(hw); int i2 = Math.Max(a, a + (int)((-hw - dx) / fs)), i3 = Math.Min(d, a + (int)((hw - dx) / fs) + 1); dx += (i2 - a) * fs; int z = j * nx + i2; for (int i = i2; i <= i3; i++, z++, dx += fs) { float lim = tmp[z] + r, sq = dx * dx + dy; if (lim > 0 && sq < lim * lim) tmp[z] = (float)Math.Sqrt(sq) - r; } }
            }
            float k = (float)soft; for (int j = j0; j <= j1; j++) for (int i = i0, z = j * nx + i0; i <= i1; i++, z++) if (tmp[z] < FAR) f[z] = SMin(f[z], tmp[z], k);
            Grow(i0, i1, j0, j1); return this;
        }
        public Field CopyOf(Field o) { Array.Copy(o.f, f, f.Length); Grow(o.x0, o.x1, o.y0, o.y1); return this; }
        void Grow(int a, int b, int g, int h) { x0 = Math.Min(x0, a); x1 = Math.Max(x1, b); y0 = Math.Min(y0, g); y1 = Math.Max(y1, h); }
        public Field Union(Field o, float k) { for (int j = o.y0; j <= o.y1; j++) for (int i = o.x0, z = j * nx + o.x0; i <= o.x1; i++, z++) f[z] = SMin(f[z], o.f[z], k); Grow(o.x0, o.x1, o.y0, o.y1); return this; }
        public double At(double px, double py)
        {
            px /= m; py /= m; int i = (int)Math.Floor(px), j = (int)Math.Floor(py); if (i < 0 || j < 0 || i >= nx - 1 || j >= ny - 1) return FAR; double u = px - i, v = py - j; int z = j * nx + i;
            return (f[z] * (1 - u) + f[z + 1] * u) * (1 - v) + (f[z + nx] * (1 - u) + f[z + nx + 1] * u) * v;
        }
        /// <summary>Độ phủ của khối tại từng điểm ảnh; tính một lần rồi dùng lại cho mọi nét vẽ bên trong.</summary>
        public double Cov(int i, int j, double iso) { if (iso != 0) return Raw(i, j, iso); if (cov == null) Bake(); return cov[j * c.W + i]; }
        float[] cov;
        void Bake() { cov = c.Rent(); int a, b, g, h; Pixels(out a, out b, out g, out h); for (int j = g; j <= h; j++) for (int i = a, z = j * c.W + a; i <= b; i++, z++) cov[z] = (float)Raw(i, j, 0); }
        double Raw(int i, int j, double iso) { double v = m == 1 ? f[j * nx + i] : At(i, j); v = .5 - (v - iso) * c.s; return v <= 0 ? 0 : v >= 1 ? 1 : v; }
        void Pixels(out int a, out int b, out int g, out int h) { a = Math.Max(0, x0 * m); b = Math.Min(c.W - 1, (x1 + 1) * m); g = Math.Max(0, y0 * m); h = Math.Min(c.H - 1, (y1 + 1) * m); }
        public void Fill(double iso, Rgba col) { int a, b, g, h; Pixels(out a, out b, out g, out h); for (int j = g; j <= h; j++) for (int i = a; i <= b; i++) { double v = Cov(i, j, iso); if (v > 0) c.Blend(j * c.W + i, col, v); } }
        /// <summary>Bóng mềm toả quanh mép khối, chỉ rơi lên phần nằm trong clip.</summary>
        public void SoftEdge(Rgba col, double amount, Field clip)
        {
            if (amount < .02) return; int a, b, g, h; Pixels(out a, out b, out g, out h); double al = col.a * Math.Min(1, amount) * .27, sx = .2 * c.s, sy = -.7 * c.s; Rgba ink = col; ink.a = 1;
            double[] lut = new double[130]; for (int z = 0; z < 130; z++) { double keep = 1; for (double wd = 1; wd <= 11; wd += 1.25) keep *= 1 - al * Meo.Cl(.5 - (z / 20.0 - wd / 2) * c.s, 0, 1); lut[z] = 1 - keep; }
            for (int j = g; j <= h; j++) for (int i = a; i <= b; i++)
                {
                    double cl = clip.Cov(i, j, 0); if (cl <= 0) continue; double d = Math.Abs(At(i + sx, j + sy)); if (d > 6) continue; c.Blend(j * c.W + i, ink, lut[(int)(d * 20)] * cl);
                }
        }
        /// <summary>Viền sáng tối mềm chạy theo mép ngoài cùng (dùng cho mèo có khối).</summary>
        public void Rim(Rgba shade, Rgba lite)
        {
            int a, b, g, h; Pixels(out a, out b, out g, out h); double[] so = { .55, 1.1, 1.7 }, lo = { .5, 1, 1.6 };
            for (int j = g; j <= h; j++) for (int i = a; i <= b; i++)
                {
                    double cl = Cov(i, j, 0); if (cl <= 0) continue; if (f[(j / m) * nx + i / m] < -5.2) continue;
                    foreach (double o in so) c.Blend(j * c.W + i, shade, .42 * cl * Meo.Cl(.5 + At(i + 1.3 * o * c.s, j + 2.1 * o * c.s) * c.s, 0, 1)); foreach (double o in lo) c.Blend(j * c.W + i, lite, .42 * cl * Meo.Cl(.5 + At(i - .8 * o * c.s, j - 1.2 * o * c.s) * c.s, 0, 1));
                }
        }
    }

    /// <summary>Dựng khung xương thành hình rồi tô.</summary>
    class HoaSi
    {
        const double R = Meo.R, PI = Math.PI, TAU = Math.PI * 2; static readonly double SE = Meo.SE, CE = Meo.CE;
        static readonly Rgba INK = Rgba.Hex(0x3b2521), CREAM = Rgba.Hex(0xfff7ea), HOT = Rgba.Hex(0xff6b4a), WHITE = Rgba.Hex(0xffffff);
        static double L(double a, double b, double t) { return a + (b - a) * t; }
        static double Sm(double a, double b, double x) { return Meo.Sm(a, b, x); }
        static double Cl(double x, double a, double b) { return Meo.Cl(x, a, b); }
        static double Sin(double a) { return Math.Sin(a); } static double Cos(double a) { return Math.Cos(a); }
        static B Pr(V a) { return new B { x = a.x, y = a.y * SE - a.z * CE, d = a.y * CE + a.z * SE, gx = a.x, gy = a.y }; }
        static B Pr(V a, double r) { B b = Pr(a); b.r = r; return b; }
        class Leg { public List<B> b = new List<B>(); public double far, m; }
        struct Spot { public double x, y, d, n, a; }
        readonly Canvas c; readonly List<float[]> pool = new List<float[]>(); int used; Meo m; Skin K; Meo.Rig f; V hd; double hcy, hsy, hcp, hsp, hcr, hsr;
        public HoaSi(Canvas cv) { c = cv; }
        Field New() { int n = Field.Size(c); if (used == pool.Count) pool.Add(new float[n]); else if (pool[used].Length != n) pool[used] = new float[n]; return new Field(c, pool[used++]); }
        /// <summary>Toạ độ trong đầu -> thế giới.</summary>
        V H(double x, double y, double z) { double y1 = y * hcr - z * hsr, z1 = y * hsr + z * hcr, x1 = x * hcp - z1 * hsp, z2 = x * hsp + z1 * hcp; return f.W(hd.x + x1 * hcy - y1 * hsy, x1 * hsy + y1 * hcy, hd.z + z2); }
        B HB(double x, double y, double z, double r) { return Pr(H(x, y, z), r); }
        Spot At(double yw, double pt) { double a = Cos(pt) * Cos(yw), b = Cos(pt) * Sin(yw), e = Sin(pt); B q = Pr(H(a * R, b * R, e * R)), i = Pr(H(a * (R - 1), b * (R - 1), e * (R - 1))); return new Spot { x = q.x, y = q.y, d = q.d, n = q.d - i.d, a = Math.Atan2(q.y - i.y, q.x - i.x) }; }
        Rgba Coat(double u, double a, double b, double dark) { return Rgba.Mix(Rgba.Mix(K.body, Rgba.Mix(K.mid, K.tip, Sm(.35, 1, Sm(a, b, u))), Sm(a, L(a, b, .55), u)), K.far, dark * (K.mask ? .3 : .6)); }
        static double Bz(double a, double b, double e, double u) { return (1 - u) * (1 - u) * a + 2 * u * (1 - u) * b + u * u * e; }
        /// <summary>Rải thêm hình tròn giữa các đốt để màu chuyển mịn.</summary>
        static void Dense(IList<B> bs, int M, double from, Action<B, double> f) { int n = bs.Count - 1; for (int j = (int)(from * n * M); j <= n * M; j++) { int a = j / M; double t = j / (double)M - a; B q = bs[a], z = bs[Math.Min(n, a + 1)]; f(new B { x = L(q.x, z.x, t), y = L(q.y, z.y, t), r = L(q.r, z.r, t) }, j / (double)(n * M)); } }
        int Fine() { return Math.Max(K.stripes ? 3 : 2, Math.Min(6, (int)Math.Ceiling(c.s * .9))); }
        static readonly double[] LegBand = { .44, .52, .63, .71 }, TailBand = { .2, .27, .37, .44, .54, .61, .71, .78, .88, 2 };
        bool Band(double u, double[] q) { if (K.stripes) for (int i = 0; i < q.Length; i += 2) if (u > q[i] && u < q[i + 1]) return true; return false; }

        public void Draw(Meo cat, Skin skin, bool bright)
        {
            m = cat; K = skin; used = 0; f = new Meo.Rig(m); double q = m.p(J.lie), sit = m.p(J.sit), br = f.br; V hip = f.hip, ch = f.ch, mid = new V((hip.x + ch.x) / 2, 0, (hip.z + ch.z) / 2 - 1.2 - m.p(J.ext) * .3);
            // ---- thân, cổ
            List<B> tor = new List<B>(), neck = new List<B>(), strp = new List<B>(); double fat = K.fat, chr = 8.4 * L(1, fat, .5);
            for (int i = 0; i <= 9; i++) { double u = i / 9.0; tor.Add(Pr(f.W(Bz(hip.x, mid.x, ch.x, u), 0, Bz(hip.z, mid.z, ch.z, u)), Bz(9.5 * fat + br * .5, 9.2 * fat, chr + br * .5, u))); }
            hd = new V(f.hb.x + m.p(J.hx), 0, f.hb.z + m.p(J.hz)); foreach (double u in new[] { 0, .33, .66, 1 }) neck.Add(Pr(f.W(L(ch.x, hd.x - 2, u), 0, L(ch.z, hd.z - 5, u)), L(8, 7, u)));
            if (K.stripes) foreach (double[] z in new[] { new[] { 1, 1.25, 1.1 }, new[] { 3, 1.45, 1.3 }, new[] { 5, 1.45, 1.3 }, new[] { 7, 1.25, 1.15 } })
                {
                    double u = z[0] / 9, x = Bz(hip.x, mid.x, ch.x, u), zz = Bz(hip.z, mid.z, ch.z, u), r = Bz(9.5 * fat, 9.2 * fat, chr, u), cd = Pr(f.W(x, 0, zz)).d;
                    for (int a = -24; a <= 24; a++) { double t = a / 24.0, g = t * z[2]; B b = Pr(f.W(x - Math.Abs(t) * 1.8, Sin(g) * r, zz + Cos(g) * r)); double n = (b.d - cd) / r; if (n > -.1) { b.r = z[1] * Math.Sqrt(1 - t * t * .98) * Sm(-.1, .2, n); strp.Add(b); } }
                }
            // ---- chân: gối gập theo tầm với
            Leg[] legs = new Leg[4];
            for (int i = 0; i < 4; i++)
            {
                bool fr = i < 2; double s = i % 2 == 1 ? -1 : 1; V b = fr ? ch : hip, rt = f.W(b.x + (fr ? .5 : -.5), s * 3.8, b.z - 1.5), ft = m.FootPos(i, f); Leg l = legs[i] = new Leg(); l.m = fr ? Cl(m.p(J.a0 + i), 0, 1) : 0; double yw = (fr ? m.yaw : m.yh.x + m.yb.x) + m.spinY, dX = Cos(yw), dY = Sin(yw);
                double vx = ft.x - rt.x, vy = ft.y - rt.y, vz = ft.z - rt.z, d = Math.Sqrt(vx * vx + vy * vy + vz * vz); if (d == 0) d = 1; double ln = fr ? 8.4 : 9.2, hh = Math.Sqrt(Math.Max(0, ln * ln - d * d / 4)) * (fr ? .55 : .9), ux = vx / d, uy = vy / d, uz = vz / d, dt = ux * dX + uy * dY, bd = fr ? -1 : 1;
                double pX = (dX - ux * dt) * bd, pY = (dY - uy * dt) * bd, pZ = -uz * dt * bd, pl = Math.Sqrt(pX * pX + pY * pY + pZ * pZ); if (pl == 0) pl = 1; double kk = hh * 1.25 * (1 - .5 * l.m) / pl, hk = fr ? 0 : L(1, 1.7, sit);
                V kn = new V(rt.x + vx * .5 + pX * kk, rt.y + vy * .5 + pY * kk, rt.z + vz * .5 + pZ * kk);
                for (int j = 0; j <= 9; j++) { double u = j / 9.0; l.b.Add(Pr(new V(Bz(rt.x, kn.x, ft.x, u), Bz(rt.y, kn.y, ft.y, u), Bz(rt.z, kn.z, ft.z, u)), Bz(fr ? 5.2 : 6.4, fr ? 4.1 : 3.6 + 2.2 * hk, 3.4, u))); }
                l.b.Add(Pr(ft, 3.7)); l.b.Add(Pr(new V(ft.x + dX * 1.6, ft.y + dY * 1.6, ft.z + .1), 3.7)); l.far = Sm(.6, -2.6, Pr(f.W(b.x, s * 4, b.z)).d - Pr(f.W(b.x, 0, b.z)).d);
            }
            // ---- đuôi, đầu, tai
            List<B> tl = new List<B>(); double td = 0; for (int i = 0; i <= Meo.TN; i++) { TailJoint t = m.tail[i]; B b = Pr(new V(t.x - m.X, t.y - m.Y, t.z), K.dog ? L(4.3, 3.0, Sm(.35, 1, i / (double)Meo.TN)) : L(3.5, 2.35, i / (double)Meo.TN)); tl.Add(b); td += b.d / (Meo.TN + 1); }
            double hy = m.p(J.hy), hp = m.p(J.hp) + .16, hr = m.p(J.hr); hcy = Cos(hy); hsy = Sin(hy); hcp = Cos(hp); hsp = Sin(hp); hcr = Cos(hr); hsr = Sin(hr); double sx = R * (K.dog ? .87 : .7), sz = -R * (K.dog ? .36 : .3), sr = R * .36; B c0 = HB(0, 0, 0, R);
            List<B> skull = new List<B> { c0, HB(0, R * .3, -R * .2, R * .84), HB(0, -R * .3, -R * .2, R * .84) }, snout = new List<B> { HB(sx, 0, sz, sr), HB(sx * .7, 0, sz * .7, sr * 1.15) }; if (K.dog) { skull.Add(HB(R * .02, R * .55, -R * .36, R * .68)); skull.Add(HB(R * .02, -R * .55, -R * .36, R * .68)); } double front = Pr(H(1, 0, 0)).d - c0.d;
            List<B>[] ear = { new List<B>(), new List<B>() }, inner = { new List<B>(), new List<B>() };
            for (int e = 0; e < 2; e++) { double s = e == 0 ? 1 : -1, w = Cl(m.p(e == 0 ? J.earL : J.earR), -.6, .6), tx = -1.5 + w * 11, ty = s * R * ((K.dog ? .93 : .98) + Math.Abs(w) * .2), tz = R * ((K.dog ? 1.4 : 1.55) - Math.Abs(w) * .35); for (int i = 0; i <= 15; i++) { double u = i / 15.0; ear[e].Add(HB(L(-.5, tx, u), L(s * R * .52, ty, u), L(R * .56, tz, u), L(R * (K.dog ? .46 : .5), K.dog ? 1.5 : 1.05, Math.Pow(u, .85)))); if (i < 13) inner[e].Add(HB(L(3.2, tx + 1.5, u), L(s * R * .55, ty, u), L(R * .66, tz - 1, u), L(R * .27, .7, u))); } }

            double air = Math.Max(0, m.lift); List<List<B>> all = new List<List<B>> { tor, neck, legs[0].b, legs[1].b, legs[2].b, legs[3].b, tl, skull, snout, ear[0], ear[1] };
            GroundShadow(all, Cl(1 - air * .013, .55, 1)); Effects(); Orbit(c0, false);
            Field Ft = New().Add(tor, 3).Add(neck, 5), Fb = New().CopyOf(Ft); foreach (Leg l in legs) Fb.Add(l.b, 3.6);
            Field Fl = New().Add(tl, 3), Fh = New().Add(skull, 3).Add(snout, 3).Add(ear[0], 4).Add(ear[1], 4), U = New().Union(Fb, 2.2f).Union(Fh, 2.2f).Union(Fl, 2.2f);
            U.Fill(1.55, bright ? K.halo : K.outline); double dm = Pr(f.W(mid.x, mid.y, mid.z)).d, dh = c0.d - dm; td -= dm;
            // ---- vẽ từ xa đến gần
            Action<Leg> paintLeg = l => Dense(l.b, Fine(), l.far > .02 ? 0 : K.flat ? .4 : .28, (b, u) => c.Disc(b.x, b.y, b.r + .25, Band(u, LegBand) ? Rgba.Mix(K.stripe, K.far, l.far * .3) : Coat(u, K.legA, K.legB, l.far), Fb)); bool plain = K.id == "den";
            Action body = () => {
                Fb.Fill(0, K.body); List<Leg> o = new List<Leg>(legs); o.Sort((a, b) => b.far.CompareTo(a.far)); if (!plain) { foreach (Leg l in o) if (l.far > .5) paintLeg(l); Ft.Fill(0, K.body); if (K.dog) Belly(tor, ch, Ft); }
                foreach (Leg l in o) if (l.far <= .5) { if (l.m > .06) New().Add(l.b.GetRange(2, l.b.Count - 2), 3).SoftEdge(K.soft, l.m, U); if (!plain && (!K.flat || K.stripes || K.dog || l.far > .02)) paintLeg(l); }
                foreach (B b in strp) c.Disc(b.x, b.y, b.r, K.stripe, Fb); };
            Action tailA = () => {
                double al = Sm(-1, 5, td) * (K.dog ? 1.6 : K.flat ? .55 : 1); Fl.SoftEdge(K.soft, al, U);
                if (al > .02) { B b = tl[1]; c.Ellipse(b.x, b.y, 1, 0, 0, 1, 12, K.body, Ft, r => { double t = (r * 12 - 4) / 8; return K.body.Alpha(t <= 0 ? 1 : t < .4 ? L(1, .85, t / .4) : L(.85, 0, (t - .4) / .6)); }); }
                if (K.flat && !K.stripes && !K.dog) Fl.Fill(0, K.body); else Dense(tl, Fine(), 0, (b, u) => c.Disc(b.x, b.y, b.r + 1.5, Band(u, TailBand) ? K.stripe : Coat(u, K.tailA, K.tailB, 0), Fl)); };
            Action headA = () => { Fh.SoftEdge(K.soft, Sm(0, 4, dh), U); Head(Fh, c0, front, ear, inner, sx, sz, sr); };
            List<KeyValuePair<double, Action>> order = new List<KeyValuePair<double, Action>> { new KeyValuePair<double, Action>(0, body), new KeyValuePair<double, Action>(td, tailA), new KeyValuePair<double, Action>(dh, headA) }; order.Sort((a, b) => a.Key.CompareTo(b.Key)); foreach (KeyValuePair<double, Action> z in order) z.Value();
            // ---- phần tay thật sự nằm trước mặt
            if (dh > 0) foreach (Leg l in legs) if (l.m > .06)
                    {
                        int i = l.b.Count; while (i > 0) { B b = l.b[i - 1]; double x = b.x - c0.x, y = b.y - c0.y, h2 = R * R * .95 - x * x - y * y; if (b.d + b.r * .6 < c0.d + (h2 > 0 ? Math.Sqrt(h2) : 0)) break; i--; }
                        List<B> bs = l.b.GetRange(i, l.b.Count - i); if (bs.Count < 2) continue; Field Fa = New().Add(bs, 3); double n = l.b.Count - 1; int i0 = i; Fa.SoftEdge(K.soft, 1, U); Dense(bs, Fine(), 0, (b, u) => c.Disc(b.x, b.y, b.r + .3, Coat((i0 + u * (bs.Count - 1)) / n, K.legA, K.legB, 0), Fa));
                    }
            if (!K.flat) U.Rim(K.shade, K.lite); Orbit(c0, true); Emotes(c0);
        }

        void Head(Field Fh, B c0, double front, List<B>[] ear, List<B>[] inner, double sx, double sz, double sr)
        {
            Fh.Fill(0, K.body); if (K.id != "den") foreach (List<B> e in ear) for (int i = 0; i < e.Count; i++) c.Disc(e[i].x, e[i].y, e[i].r + .3, K.dog ? Rgba.Mix(K.body, K.earTip, Sm(.1, .8, i / 15.0)) : Coat(i / 15.0, -.25, .42, 0), Fh);
            double fa = Sm(.12, .4, front); if (K.earIn && fa > 0) foreach (List<B> e in inner) foreach (B b in e) c.Disc(b.x, b.y, b.r, K.ear.Alpha(fa), Fh);
            if (K.earIn || !K.flat) c.Ellipse(c0.x, c0.y, 1, 0, 0, 1, R * .98, K.body, Fh, r => { double t = (r * .98 - .55) / .43; return K.body.Alpha(t <= 0 ? 1 : t < .7 ? L(1, .9, t / .7) : L(.9, 0, (t - .7) / .3)); });
            if (K.mask) foreach (double[] z in new[] { new[] { 0, -.32, .62, .95 }, new[] { .34, -.3, .5, .7 }, new[] { -.34, -.3, .5, .7 }, new[] { 0, .08, .4, .7 }, new[] { .42, .02, .42, .5 }, new[] { -.42, .02, .42, .5 }, new[] { 0, .4, .26, .5 } })
                {
                    Spot q = At(z[0], z[1]); if (q.n < -.15) continue; double al = z[3] * Sm(-.15, .3, q.n), n = Math.Max(.3, q.n), ca = Cos(q.a), sa = Sin(q.a); Rgba a = new Rgba(92, 60, 52, 1), b = new Rgba(98, 65, 56, .8), e = new Rgba(120, 84, 70, 0);
                    c.Ellipse(q.x, q.y, ca * n, -sa, sa * n, ca, R * z[2], a, Fh, r => { double t = (r * 32 - 2) / 30; return (t <= 0 ? a : t < .45 ? Rgba.Mix(a, b, t / .45) : Rgba.Mix(b, e, (t - .45) / .55)).Alpha(al); });
                }
            if (K.stripes) foreach (double[] z in new[] { new[] { 0, .62, 0, 2.1, 1.25 }, new[] { .3, .66, .42, 1.9, 1.05 }, new[] { -.3, .66, -.42, 1.9, 1.05 }, new[] { 1.02, .02, 1.6, .12, .85 }, new[] { -1.02, .02, -1.6, .12, .85 }, new[] { 1.0, -.24, 1.55, -.2, .8 }, new[] { -1.0, -.24, -1.55, -.2, .8 } })
                    for (int i = 0; i <= 22; i++) { double u = i / 22.0; Spot q = At(L(z[0], z[2], u), L(z[1], z[3], u)); if (q.n > -.05) c.Disc(q.x, q.y, z[4] * Math.Sqrt(Math.Max(.03, 1 - (2 * u - 1) * (2 * u - 1))) * Sm(-.05, .3, q.n), K.stripe, Fh); }
            if (K.dog) DogFace(Fh, c0, front, sx, sz, sr);
            // ---- mắt: lòng đen lớn, viền màu, 2 đốm sáng
            double lid = Cl(m.p(J.lid), 0, 1), hap = Cl(m.p(J.happy), 0, 1), dz = Cl(m.p(J.diz), 0, 1), wd = 1 + .13 * m.p(J.wide);
            foreach (int s in new[] { 1, -1 })
            {
                Spot e = At(s * .56, .02); if (e.n < .04) continue; double r = R * .29, n = Math.Max(.42, Math.Min(1, e.n * 1.12)), al = Sm(.04, .22, e.n), ca = Cos(e.a), sa = Sin(e.a); double m0 = ca * ca * n + sa * sa, m1 = ca * sa * (n - 1), m3 = sa * sa * n + ca * ca; // R(a).S(n,1).R(-a)
                double op = (1 - lid) * (1 - dz);
                if (op > .08)
                {
                    double a = al * Sm(.08, .3, op), kx = wd, ky = wd * Math.Max(.1, op), q0 = m0 * kx, q1 = m1 * ky, q2 = m1 * kx, q3 = m3 * ky; Action<double, double, double, Rgba> C = (x, y, q, col) => c.Ellipse(e.x + (q0 * x + q1 * y) * r, e.y + (q2 * x + q3 * y) * r, q0, q1, q2, q3, q * r, col.Alpha(a), Fh);
                    if (!K.flat) C(0, 0, 1.09, K.eyeRim); C(0, 0, 1, K.eyeRing); double gx = m.p(J.gx) * .17, gy = m.p(J.gy) * .13; C(gx * .42, gy * .5, L(.77, .83, Cl(m.p(J.wide), 0, 1)), Rgba.Hex(0x09070d)); C(-.27 + gx * 1.1, -.3 + gy * 1.1, .19, WHITE); C(.3 + gx * 1.1, .3 + gy * 1.1, .085, WHITE.Alpha(.85));
                }
                double sh = lid * (1 - dz);
                if (sh > .55) { double y0 = L(-.1, .3, hap) * r, b = L(.62, -.75, hap) * r * 1.5; double[] pt = new double[22]; for (int i = 0; i <= 10; i++) { double u = i / 10.0, x = L(-r * .92, r * .92, u), y = Bz(y0, b, y0, u); pt[i * 2] = e.x + m0 * x + m1 * y; pt[i * 2 + 1] = e.y + m1 * x + m3 * y; } c.Poly(pt, false, 1.35, K.lid.Alpha(al * Sm(.55, .9, sh)), Fh); }
                if (dz > .1) { c.Ellipse(e.x, e.y, m0, m1, m1, m3, r * 1.05, K.dizzy.Alpha(al * dz), Fh); double[] pt = new double[88]; for (int i = 0; i < 44; i++) { double a = i * .3, q = r * .98 * a / 13, x = Cos(a + m.t * 7) * q, y = Sin(a + m.t * 7) * q; pt[i * 2] = e.x + m0 * x + m1 * y; pt[i * 2 + 1] = e.y + m1 * x + m3 * y; } c.Poly(pt, false, .95, Rgba.Hex(0x24130f).Alpha(al * dz), Fh); }
            }
            if (K.dog) { DogNose(front, sx, sz, sr); return; }
            if (!K.flat && front > -.3) { double a = Cos(.38), b = Sin(.38); B o = Pr(H(sx + a * sr, 0, sz + b * sr)), i = Pr(H(sx + a * (sr - 1), 0, sz + b * (sr - 1))); double n = o.d - i.d; if (n > -.1) { double al = Sm(-.1, .1, n); c.Ellipse(o.x, o.y, 1.65 * Math.Max(.55, Math.Min(1, Math.Abs(front) + .2)), 0, 0, 1.15, 1, K.nose.Alpha(al), null); c.Disc(o.x - .45, o.y - .4, .32, WHITE.Alpha(.6 * al), null); } }
        }

        /// <summary>Mảng kem trên mặt chó: hai má, cằm, mõm và hai chấm lông mày.</summary>
        void DogFace(Field Fh, B c0, double front, double sx, double sz, double sr)
        {
            foreach (double[] z in new[] { new[] { .74, -.42, .5 }, new[] { -.74, -.42, .5 }, new[] { 1.12, -.5, .4 }, new[] { -1.12, -.5, .4 }, new[] { 0, -.62, .6 }, new[] { .4, .56, .115 }, new[] { -.4, .56, .115 } })
            { Spot q = At(z[0], z[1]); if (q.n < .02) continue; double n = Math.Max(.08, q.n), ca = Cos(q.a), sa = Sin(q.a); c.Ellipse(q.x, q.y, ca * n, -sa, sa * n, ca, R * z[2], K.cream, Fh); }
            foreach (double k in new[] { .72, 1 }) { B b = HB(sx * k, 0, sz * k, sr * (k < 1 ? 1.12 : 1) + .35); c.Disc(b.x, b.y, b.r, K.cream, Fh); }
            double back = Sm(.02, .3, -front); if (back > 0) c.Disc(c0.x, c0.y, R * 1.02, K.body.Alpha(back), Fh); // nhìn từ sau thì sọ che mõm
        }
        void DogNose(double front, double sx, double sz, double sr)
        {
            double a = Cos(.5), b = Sin(.5); B o = Pr(H(sx + a * sr, 0, sz + b * sr)), i = Pr(H(sx + a * (sr - 1), 0, sz + b * (sr - 1))); double n = o.d - i.d, al = Sm(-.28, -.05, n); if (al <= 0) return;
            double w = 2.35 * Math.Max(.62, Math.Min(1, Math.Abs(front) + .25)); c.Ellipse(o.x, o.y, w, 0, 0, 1.75, 1, K.nose.Alpha(al), null); c.Ellipse(o.x - w * .28, o.y - .65, w * .3, 0, 0, .42, 1, WHITE.Alpha(.75 * al), null);
        }
        /// <summary>Ngực và bụng kem của chó, bám theo thân nên xoay hướng nào cũng đúng chỗ.</summary>
        void Belly(List<B> tor, V ch, Field Ft)
        {
            for (int i = 2; i < tor.Count; i++) { B b = tor[i]; double u = i / 9.0; V z = f.W(L(f.hip.x, ch.x, u), 0, L(f.hip.z, ch.z, u) - 6.2); B q = Pr(z); c.Disc(q.x, q.y, b.r * .6, K.cream, Ft); }
            double fw = Pr(f.W(ch.x + 6, 0, ch.z)).d - Pr(f.W(ch.x, 0, ch.z)).d, r = 8.2 * Sm(-2.4, 2, fw); if (r > .4) { B q = Pr(f.W(ch.x + 5, 0, ch.z - 1.5)); c.Disc(q.x, q.y, r, K.cream, Ft); }
        }

        void GroundShadow(List<List<B>> all, double lf)
        {
            Field t = New(); float[] a = t.f; int n = Math.Min(a.Length, c.W * c.H); if (shadow == null || shadow.Length != c.W * c.H) shadow = new float[c.W * c.H]; else Array.Clear(shadow, 0, shadow.Length); used--; int x0 = c.W, x1 = -1, y0 = c.H, y1 = -1;
            foreach (List<B> g in all) foreach (B b in g)
                {
                    double r = b.r * lf, y = b.gy * SE; int i0, i1, j0, j1; if (!c.Box(b.gx, y, r, r * SE, out i0, out i1, out j0, out j1)) continue; x0 = Math.Min(x0, i0); x1 = Math.Max(x1, i1); y0 = Math.Min(y0, j0); y1 = Math.Max(y1, j1);
                    double e0 = .6 / c.s / SE, big = (r + e0) * (r + e0), small = r > e0 ? (r - e0) * (r - e0) : -1;
                    for (int j = j0; j <= j1; j++) { double v = (c.UY(j) - y) / SE, v2 = v * v; for (int i = i0, z = j * c.W + i0; i <= i1; i++, z++) { if (shadow[z] >= 1) continue; double u = c.UX(i) - b.gx, l = u * u + v2; if (l >= big) continue; if (l <= small) { shadow[z] = 1; continue; } l = Math.Sqrt(l); double gr = Math.Sqrt(u * u + v2 / (SE * SE)) / Math.Max(l, 1e-6); float q = (float)Cl(.5 - (l - r) / gr * c.s, 0, 1); if (q > shadow[z]) shadow[z] = q; } }
                }
            Rgba col = new Rgba(20, 24, 30, .2); for (int j = y0; j <= y1; j++) for (int i = x0; i <= x1; i++) { float q = shadow[j * c.W + i]; if (q > 0) c.Blend(j * c.W + i, col, q); }
        }
        float[] shadow;
        void Effects()
        {
            foreach (Fx e in m.fx)
            {
                double x = e.x - m.X, y = (e.y - m.Y) * SE, l = Math.Max(0, e.l) * (1 - Sm(50, 66, Math.Abs(x))) * (1 - Sm(50, 80, Math.Abs(y))); if (l <= 0) continue;
                if (e.ring) { double r = 5 + (1 - e.l) * 9; double[] q = new double[58]; for (int i = 0; i < 29; i++) { q[i * 2] = x + Cos(i * TAU / 28) * r; q[i * 2 + 1] = y + Sin(i * TAU / 28) * r * SE; } c.Poly(q, false, 2, INK.Alpha(l * .3), null); c.Poly(q, false, 1.1, CREAM.Alpha(l), null); }
                else { double r = e.r * (1.7 - e.l * .7); c.Disc(x, y - e.z, r + .5, INK.Alpha(l * .16), null); c.Disc(x, y - e.z, r, CREAM.Alpha(l * .6), null); }
            }
        }
        void Orbit(B c0, bool front)
        {
            double st = m.p(J.star), ld = m.p(J.load);
            if (st > .02) for (int i = 0; i < 4; i++) { double a = m.t * 4 + i * TAU / 4; if (Sin(a) > 0 != front) continue; double x = c0.x + Cos(a) * 17, y = c0.y - R * 1.3 + Sin(a) * 5.5; double[] q = new double[20]; for (int j = 0; j < 10; j++) { double r = (j % 2 == 1 ? 1.5 : 3.5) * st, g = a + j * PI / 5; q[j * 2] = x + Cos(g) * r; q[j * 2 + 1] = y + Sin(g) * r; } c.Poly(q, true, .85 * st, INK, null); c.Poly(q, true, 0, Rgba.Hex(0xffe07a), null); }
            if (ld > .02) for (int i = 0; i < 8; i++) { double a = m.t * 4 + i * TAU / 8; if (Sin(a) > 0 != front) continue; double x = c0.x + Cos(a) * 18, y = c0.y - R * 1.3 + Sin(a) * 5.5, r = (.9 + i * .27) * ld; c.Disc(x, y, r + .9, INK, null); c.Disc(x, y, r, HOT, null); }
        }
        static double[] Curve(double x, double y, double s, params double[] b) { int n = b.Length / 8; double[] q = new double[n * 20]; for (int i = 0; i < n; i++) for (int j = 0; j < 10; j++) { double u = j / 10.0, v = 1 - u; for (int k = 0; k < 2; k++) q[(i * 10 + j) * 2 + k] = (k == 0 ? x : y) + s * (v * v * v * b[i * 8 + k] + 3 * v * v * u * b[i * 8 + 2 + k] + 3 * v * u * u * b[i * 8 + 4 + k] + u * u * u * b[i * 8 + 6 + k]); } return q; }
        void Emotes(B c0)
        {
            double ht = m.p(J.heart), say = m.p(J.say);
            if (ht > .03) for (int i = 0; i < 3; i++) { double u = (m.t * .65 + i / 3.0) % 1, s = 1.7 * Sin(PI * u) * ht; if (s < .05) continue; double[] q = Curve(c0.x + (i - 1) * 13 + Sin(u * 7 + i) * 2, c0.y - R * 1.1 - u * 20, s, 0, 1.6, -3.6, -.8, -1.6, -3.2, 0, -1.3, 0, -1.3, 1.6, -3.2, 3.6, -.8, 0, 1.6); c.Poly(q, true, .5 * s, INK, null); c.Poly(q, true, 0, Rgba.Hex(0xff5a6e), null); }
            if (say > .03)
            {
                double s = say, d = m.X * m.k > m.w * .72 ? -1 : 1, x = c0.x + d * R * .95, y = c0.y - R * 1.15; Func<double[], double[]> T = p => { double[] q = new double[p.Length]; for (int i = 0; i < p.Length; i += 2) { q[i] = x + p[i] * s; q[i + 1] = y + p[i + 1] * s; } return q; };
                double[] box = new double[72]; double bx = d > 0 ? 0 : -27; for (int i = 0; i < 36; i++) { double a = (i + .5) * TAU / 36, ca = Cos(a), sa = Sin(a); box[i * 2] = bx + 13.5 + Math.Sign(ca) * 7.5 + ca * 6; box[i * 2 + 1] = -6.75 + Math.Sign(sa) * .25 + sa * 6; }
                double[] t1 = T(box), t2 = T(new[] { d * 3, -3, -d * 2.5, 3.5, d * 9, -2 }); c.Poly(t1, true, 1.2 * s, INK, null); c.Poly(t2, true, 1.2 * s, INK, null); c.Poly(t1, true, 0, WHITE, null); c.Poly(t2, true, 0, WHITE, null);
                double ox = d * 13.5 - (K.dog ? 9.1 : 8.2), oy = -6.6; Action<double[]> S = p => { for (int i = 0; i < p.Length; i += 2) { p[i] += ox; p[i + 1] += oy; } c.Poly(T(p), false, 1.3 * s, INK, null); };
                if (K.dog)
                {   // Gâu!
                    double[] g = new double[34]; for (int i = 0; i < 16; i++) { double a = -.65 - i * 5.45 / 15; g[i * 2] = 2.8 + Cos(a) * 2.75; g[i * 2 + 1] = Sin(a) * 2.75; } g[32] = 3.3; g[33] = .5; S(g);
                    double[] v = new double[34]; for (int i = 0; i < 17; i++) { v[i * 2] = 9 + Cos(i * TAU / 16) * 1.85; v[i * 2 + 1] = 1 + Sin(i * TAU / 16) * 1.85; } S(v); S(new[] { 10.9, -.8, 10.9, 2.8 }); S(new[] { 7.7, -2.1, 9, -3.4, 10.3, -2.1 });
                    double[] w = new double[22]; w[0] = 12.8; w[1] = -.8; for (int i = 0; i < 9; i++) { double a = PI - i * PI / 8; w[i * 2 + 2] = 14.35 + Cos(a) * 1.55; w[i * 2 + 3] = 1.25 + Sin(a) * 1.55; } w[20] = 15.9; w[21] = -.8; S(w); S(new[] { 15.9, -.8, 15.9, 2.8 }); S(new[] { 18.3, -2.8, 18.3, .8 }); S(new[] { 18.3, 2.75 }); return;
                }
                S(new[] { 0, 2.8, 0, -2.8, 2.3, .8, 4.6, -2.8, 4.6, 2.8 }); double[] e = new double[26]; e[0] = 6.3; e[1] = 1; for (int i = 0; i < 12; i++) { double a = -i * 5.2 / 11; e[i * 2 + 2] = 8.2 + Cos(a) * 1.85; e[i * 2 + 3] = 1 + Sin(a) * 1.85; } S(e); double[] o = new double[34]; for (int i = 0; i < 17; i++) { o[i * 2] = 13 + Cos(i * TAU / 16) * 1.85; o[i * 2 + 1] = 1 + Sin(i * TAU / 16) * 1.85; } S(o); S(new[] { 16.9, -2.8, 16.9, .8 }); S(new[] { 16.9, 2.75 });
            }
            if (m.p(J.lie) > .85) for (int i = 0; i < 3; i++) { double u = (m.t * .36 + i / 3.0) % 1, g = 4 + u * 6, x = c0.x + 8 + u * 7 + Sin(u * 6), y = c0.y - R - 4 - u * 20, a = Sin(u * PI), w = g * .23, h = g * .27; double[] z = { x - w, y - h, x + w, y - h, x - w, y + h, x + w, y + h }; c.Poly(z, false, g * .15 + 1.5, INK.Alpha(a * .75), null); c.Poly(z, false, g * .15, CREAM.Alpha(a), null); }
        }

        /// <summary>Cuộn len; gốc toạ độ là tâm cuộn.</summary>
        public void Yarn(Meo m)
        {
            const double r = 7.2; List<double> t = new List<double> { 4, 4 }; double px = 4, py = 4;
            for (int i = 0; i < m.thread.Length - 1; i++) { double ax = m.thread[i][0] - m.yx, ay = (m.thread[i][1] - m.yy) * SE, bx = (ax + m.thread[i + 1][0] - m.yx) / 2, by = (ay + (m.thread[i + 1][1] - m.yy) * SE) / 2; for (int j = 1; j <= 4; j++) { t.Add(Bz(px, ax, bx, j / 4.0)); t.Add(Bz(py, ay, by, j / 4.0)); } px = bx; py = by; }
            double[] th = t.ToArray(); c.Poly(th, false, 2.6, INK, null); c.Poly(th, false, 1.2, Rgba.Hex(0xff9a80), null);
            c.Ellipse(0, r * .9, r, 0, 0, r * .4, 1, new Rgba(20, 24, 30, .2), null); c.Disc(0, 0, r + 1.4, INK, null); c.Disc(0, 0, r, HOT, null); double ca = Cos(m.ya), sa = Sin(m.ya), c2 = Cos(1.9), s2 = Sin(1.9); int a, b, g, h; if (!c.Box(0, 0, r, r, out a, out b, out g, out h)) return; Rgba li = Rgba.Hex(0xffb09c);
            for (int j = g; j <= h; j++) for (int i = a; i <= b; i++)
                {
                    double X = c.UX(i), Y = c.UY(j), l = Math.Sqrt(X * X + Y * Y), clip = Cl(.5 - (l - r) * c.s, 0, 1); if (clip <= 0) continue; double u = X * ca + Y * sa, v = -X * sa + Y * ca, in2 = Cl(.5 - (Math.Sqrt((u - r * .75) * (u - r * .75) + (v - r * .55) * (v - r * .55)) - r * 1.05) * c.s, 0, 1), u2 = u * c2 + v * s2, v2 = -u * s2 + v * c2;
                    c.Blend(j * c.W + i, li, clip * L(Lines(u + r * 1.25, v), Lines(u2 + r * 1.3, v2), in2));
                }
        }
        double Lines(double x, double y) { double l = Math.Sqrt(x * x + y * y) / 7.2 - .45, q = Math.Abs(l - Math.Round(l / .33) * .33) * 7.2; return l < -.1 ? 0 : Cl(.5 - (q - .4) * c.s, 0, 1); }
    }
}
