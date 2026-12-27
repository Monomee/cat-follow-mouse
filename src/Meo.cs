// Mèo theo chuột - phần CHUYỂN ĐỘNG.
// Mỗi khớp là một lò xo; động tác chỉ đặt "đích", lò xo lo phần mượt.
// Hệ toạ độ thân: x = trước, y = ngang, z = lên. Mặt đất: X = phải, Y = về phía người xem.
using System;
using System.Collections.Generic;

namespace MeoTheoChuot
{
    struct V { public double x, y, z; public V(double a, double b, double c) { x = a; y = b; z = c; } }
    /// <summary>Hình tròn đã chiếu lên màn hình. d = độ sâu (càng lớn càng gần người xem).</summary>
    struct B { public double x, y, d, gx, gy, r; }
    class Spring { public double x, v; public void Step(double target, double w, double z, double dt) { v += (w * w * (target - x) - 2 * z * w * v) * dt; x += v * dt; } }
    class Foot { public double x, y, z, s = -1, fx, fy, d = .2, h = 5; }
    class TailJoint { public double x, y, z, vx, vy, vz; }
    class Fx { public bool ring; public double x, y, r, l, z; }

    /// <summary>Tên các khớp. Thêm khớp mới: thêm vào đây và vào bảng Meo.Tune.</summary>
    enum J { rear, bow, sit, lie, pit, rol, sq, hy, hp, hr, mouth, lid, happy, wide, diz, a0, a1, ax0, ax1, ay0, ay1, az0, az1, air, tup, earL, earR, star, heart, load, say, ext, bob, hx, hz, gx, gy, COUNT }

    /// <summary>Đích của các khớp trong một bước mô phỏng.</summary>
    class Goal
    {
        public double[] v = new double[(int)J.COUNT];
        public double ear, spinY, spinR, lift;
        public double this[J j] { get { return v[(int)j]; } set { v[(int)j] = value; } }
        public void Reset()
        {
            Array.Clear(v, 0, v.Length); ear = spinY = spinR = lift = 0;
            this[J.ax0] = this[J.ax1] = 11; this[J.ay0] = 6; this[J.ay1] = -6; this[J.az0] = this[J.az1] = 10;
        }
    }
    class Act
    {
        public string id, name; public double d; public bool turn, sit, hold; public double hitAt = -1; public int hitMask;
        public Action<double, Goal> f;
    }

    class Meo
    {
        // ---- hàm toán ngắn ----
        public const double PI = Math.PI, TAU = Math.PI * 2;
        public static double L(double a, double b, double t) { return a + (b - a) * t; }
        public static double Cl(double x, double a, double b) { return Math.Max(a, Math.Min(b, x)); }
        public static double Sm(double a, double b, double x) { x = Cl((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
        public static double Arc(double a) { return Math.Atan2(Math.Sin(a), Math.Cos(a)); }
        static double Bell(double u) { double s = Math.Sin(PI * Cl(u, 0, 1)); return s * s; }
        static double Hyp(double a, double b) { return Math.Sqrt(a * a + b * b); }
        static double Sin(double a) { return Math.Sin(a); }
        static double Cos(double a) { return Math.Cos(a); }

        public static readonly double SE = Math.Sin(.42), CE = Math.Cos(.42);
        public const double R = 13.2, LEG = 9.6, TS = 1.95; public const int TN = 20;

        // ---- độ cứng và độ nảy của từng khớp: {tần số, giảm chấn} ----
        static readonly Dictionary<J, double[]> Tune = new Dictionary<J, double[]> {
            {J.rear,new[]{17,.75}},{J.bow,new[]{12,.9}},{J.sit,new[]{9,.85}},{J.lie,new[]{6.5,.95}},{J.pit,new[]{18,.7}},{J.rol,new[]{14,.75}},{J.sq,new[]{25,.42}},
            {J.hy,new[]{13,.8}},{J.hp,new[]{14,.74}},{J.hr,new[]{12,.6}},{J.mouth,new[]{20,.9}},{J.lid,new[]{34,1.0}},{J.happy,new[]{18,1.0}},{J.wide,new[]{17,.55}},{J.diz,new[]{13,1.0}},
            {J.a0,new[]{26,.8}},{J.a1,new[]{26,.8}},{J.ax0,new[]{36,.66}},{J.ax1,new[]{36,.66}},{J.ay0,new[]{30,.8}},{J.ay1,new[]{30,.8}},{J.az0,new[]{38,.62}},{J.az1,new[]{38,.62}},
            {J.air,new[]{34,1.0}},{J.tup,new[]{7,.7}},{J.earL,new[]{23,.38}},{J.earR,new[]{26,.38}},{J.star,new[]{13,.7}},{J.heart,new[]{12,.8}},{J.load,new[]{12,.8}},{J.say,new[]{19,.6}},
            {J.ext,new[]{28,.9}},{J.bob,new[]{30,.9}},{J.hx,new[]{24,.72}},{J.hz,new[]{21,.62}},{J.gx,new[]{16,.9}},{J.gy,new[]{16,.9}} };

        // ---- động tác ----
        public static readonly List<Act> Acts = new List<Act>();
        static readonly Dictionary<string, Act> ById = new Dictionary<string, Act>();
        static void Add(Act a) { Acts.Add(a); ById[a.id] = a; }
        public static Act Get(string id) { Act a; return id != null && ById.TryGetValue(id, out a) ? a : null; }
        static void Slap(Goal q, int i, double u)
        {
            double s = i == 1 ? -1 : 1, w = Sm(0, .16, u) * (1 - Sm(.72, .95, u)), h = Sm(.4, .5, u);
            q[J.a0 + i] = w; q[J.ax0 + i] = L(15, 24, h); q[J.ay0 + i] = s * L(17, 6.5, h); q[J.az0 + i] = L(30, 3, h);
            q[J.rear] = Math.Max(q[J.rear], .3 * w * (1 - h)); q[J.hp] += w * L(.1, -.28, h); q[J.hr] += -s * .16 * w; q[J.wide] = .6 * w; q[J.pit] += L(.05, -.08, h) * w;
        }
        static Meo()
        {
            Add(new Act { id = "pawL", name = "Vỗ trái", d = .62, turn = true, hitAt = .47, hitMask = 2, f = (u, q) => Slap(q, 1, u) });
            Add(new Act { id = "pawR", name = "Vỗ phải", d = .62, turn = true, hitAt = .47, hitMask = 1, f = (u, q) => Slap(q, 0, u) });
            Add(new Act { id = "both", name = "Vồ hai chân", d = .8, turn = true, hitAt = .52, hitMask = 3, f = (u, q) => {
                double w = Sm(0, .16, u) * (1 - Sm(.76, .96, u)), h = Sm(.44, .55, u);
                for (int i = 0; i < 2; i++) { q[J.a0 + i] = w; q[J.ax0 + i] = L(12, 24, h); q[J.ay0 + i] = (i == 1 ? -1 : 1) * L(17.5, 7, h); q[J.az0 + i] = L(33, 3, h); }
                q[J.rear] = w * L(1, -.1, h); q[J.bow] = .35 * h * w; q[J.wide] = w; q[J.tup] = .5 * w; } });
            Add(new Act { id = "roll", name = "Lăn", d = .78, f = (u, q) => { q[J.air] = u > .1 && u < .84 ? 1 : 0; q.spinR = TAU * Sm(.08, .9, u); q.lift = 8 * Bell((u - .05) / .85); q[J.lid] = 1; q[J.bow] = u < .12 ? .25 : 0; } });
            Add(new Act { id = "jump", name = "Nhảy", d = .95, hitAt = .76, hitMask = 0, f = (u, q) => {
                double a = Cl((u - .2) / .54, 0, 1); bool fly = a > 0 && a < 1;
                q[J.sq] = u < .2 ? -.24 : fly ? .12 * Cos(PI * a) : 0; q.lift = 30 * 4 * a * (1 - a); q[J.air] = a > 0 && a < .93 ? .8 : 0; q[J.pit] = fly ? .3 * Cos(PI * a) : 0; q[J.wide] = 1; q.ear = fly ? -.5 * Cos(PI * a) : 0; } });
            Add(new Act { id = "meow", name = "Kêu", d = 1.25, f = (u, q) => { double w = Sm(0, .16, u) * (1 - Sm(.62, .85, u)); q[J.hp] += .36 * w; q[J.mouth] = w; q[J.lid] = w; q[J.say] = w; q[J.sq] = .05 * w * Sin(u * 34); q[J.tup] = .5 * w; } });
            Add(new Act { id = "purr", name = "Cưng nựng", d = 2.6, f = (u, q) => { double w = Sm(0, .1, u) * (1 - Sm(.86, 1, u)); q[J.hr] += .3 * w * Sin(u * 17); q[J.hy] += .2 * w * Cos(u * 17); q[J.rol] = .07 * w * Sin(u * 17 - 1); q[J.happy] = w; q[J.lid] = w; q[J.heart] = w; q[J.tup] = w; q[J.hp] += .12 * w; } });
            Add(new Act { id = "lick", name = "Liếm chân", d = 3.2, sit = true, f = (u, q) => { double w = Sm(0, .12, u) * (1 - Sm(.84, .96, u)), l = Sin(u * 46); q[J.a1] = w; q[J.ax1] = 24.5; q[J.ay1] = -1.5 + l * .6; q[J.az1] = 21 + l * 2.2; q[J.hp] -= w * (.2 + l * .16); q[J.hr] -= .2 * w; q[J.hy] -= .12 * w; q[J.lid] = w; q[J.mouth] = w * (.25 + .2 * l); } });
            Add(new Act { id = "stretch", name = "Vươn vai", d = 2.2, f = (u, q) => { double w = Sm(0, .24, u) * (1 - Sm(.7, .92, u)); q[J.bow] = w; q[J.tup] = 1.1 * w; q[J.mouth] = Bell((u - .18) / .55); q[J.lid] = w; q[J.hp] += .42 * w; q[J.sq] = .015 * Sin(u * 90) * w; q.ear = -.35 * w; } });
            Add(new Act { id = "dizzy", name = "Chóng mặt", d = 4.2, f = (u, q) => {
                q.spinY = TAU * 3 * Sm(0, .4, u); double f = Sm(.38, .44, u) * (1 - Sm(.8, .86, u));
                q[J.rol] = 1.35 * f + .13 * Sin(u * 50) * Sm(.2, .36, u) * (1 - Sm(.38, .4, u)); q.lift = -4 * Sm(.4, .46, u) * (1 - Sm(.8, .88, u)); q[J.air] = f; q[J.diz] = u < .88 ? Sm(.1, .3, u) : 0; q[J.star] = f; q[J.mouth] = .4 * f; q[J.hr] += .16 * Sin(u * 34) * (1 - Sm(.85, 1, u)); } });
            Add(new Act { id = "load", name = "Chờ tải", d = 3.8, sit = true, f = (u, q) => { double w = Sm(0, .08, u) * (1 - Sm(.9, 1, u)); q[J.load] = w; q[J.hp] += .2 * w; q[J.hy] += .45 * w * Sin(u * TAU * 1.5); q[J.hr] += .12 * w * Sin(u * TAU * 1.5 - .6); } });
            Add(new Act { id = "sit", name = "Ngồi", hold = true });
            Add(new Act { id = "sleep", name = "Ngủ", hold = true });
        }

        // ---- trạng thái ----
        readonly Spring[] P = new Spring[(int)J.COUNT];
        public double p(J j) { return P[(int)j].x; }
        public double X, Y, v, yaw = .95, t, idle, lift, spinY, spinR, lieSide = 1;
        double pv, om, ph, ct, blink = 3, sac, sx, sy, nextIdle = 3, face; bool hasFace, go, hit;
        public Spring yh = new Spring { x = .95 }, yb = new Spring();
        public string act, hold = ""; string nextAct; double nextAng; bool nextHas;
        public readonly Foot[] feet = { new Foot(), new Foot(), new Foot(), new Foot() };
        public readonly TailJoint[] tail = new TailJoint[TN + 1];
        public readonly List<Fx> fx = new List<Fx>();
        // con trỏ và sân chơi, tính bằng pixel
        public double w = 900, h = 600, k = 1.3, Tx, Ty; public bool pointer, desktop = true;
        // cuộn len
        public bool yarnOn = true, drag; public double yx, yy, yvx, yvy, ya, yplay, yhit; public readonly double[][] thread = new double[13][];
        public Func<double> random = new Random().NextDouble;
        readonly Goal q = new Goal(); int side = -1;

        public Meo()
        {
            for (int i = 0; i < P.Length; i++) P[i] = new Spring();
            P[(int)J.ax0].x = P[(int)J.ax1].x = P[(int)J.az0].x = P[(int)J.az1].x = 12; P[(int)J.ay0].x = 5; P[(int)J.ay1].x = -5;
            for (int i = 0; i <= TN; i++) tail[i] = new TailJoint();
            for (int i = 0; i < 13; i++) thread[i] = new double[2];
        }
        /// <summary>Đặt mèo vào vị trí (pixel) và dựng lại chân, đuôi.</summary>
        public void Place(double px, double py)
        {
            X = px / k; Y = py / (k * SE); for (int i = 0; i < 4; i++) { V a = HomeW(i); feet[i].x = a.x; feet[i].y = a.y; feet[i].s = -1; feet[i].z = 0; } ResetTail();
        }
        public void PlaceYarn(double px, double py) { yx = px / k; yy = py / (k * SE); yvx = yvy = 0; for (int i = 0; i < 13; i++) { thread[i][0] = yx + 5 + i * 3; thread[i][1] = yy + 8 + 4 * Sin(i); } }
        void ResetTail()
        {
            V b = TailBase(new Rig(this)); double a = yh.x;
            for (int i = 0; i <= TN; i++) { TailJoint q = tail[i]; q.x = X + b.x - Cos(a) * i * TS * .7; q.y = Y + b.y - Sin(a) * i * TS * .7; q.z = b.z + i * TS * .7; q.vx = q.vy = q.vz = 0; }
        }
        /// <summary>Đổi cỡ mèo mà giữ nguyên chỗ đứng trên màn hình.</summary>
        public void Resize(double nk)
        {
            double s = k / nk; k = nk; X *= s; Y *= s; yx *= s; yy *= s; foreach (Foot f in feet) { f.x *= s; f.y *= s; f.fx *= s; f.fy *= s; } foreach (double[] a in thread) { a[0] *= s; a[1] *= s; } ResetTail();
        }

        // ---- khung xương ----
        public class Rig
        {
            public V hip, ch, hb; public double br, pz; readonly double cr, sr, cp, sp, sq, iq, yc, yh, lift;
            public Rig(Meo m)
            {
                double st0 = LEG + 10 + m.p(J.bob), sit = m.p(J.sit), q = m.p(J.lie), rear = m.p(J.rear), bow = m.p(J.bow), ext = m.p(J.ext); br = Sin(m.t * (q > .5 ? 1.7 : 2.5)) * L(.28, .6, q);
                hip = new V(L(L(-9.2 - ext, -5, sit), -7.5, q), 0, L(L(st0 + 2.4 * bow - 1.8 * rear, 9, sit), 7.8, q) + br * .4);
                ch = new V(L(L(8.4 + ext - 5 * rear + 2 * bow, 5.2, sit), 7, q), 0, L(L(L(st0 + .6 + 10 * rear, st0 + 4.6, sit), 7.6, bow), 7.8, q) + br * .6);
                hb = new V(ch.x + L(L(7.2, 3, sit), 8, q) + 2 * bow, 0, L(ch.z + R * .96 - 1.5 * bow, R * .84, q) + br * .5); pz = L(st0, 8, q);
                double rol = m.p(J.rol) + m.spinR, pit = m.p(J.pit); cr = Cos(rol); sr = Sin(rol); cp = Cos(pit); sp = Sin(pit); sq = 1 + m.p(J.sq); iq = 1 / Math.Sqrt(Math.Max(.5, sq)); yc = m.yaw + m.spinY; yh = m.yh.x + m.yb.x + m.spinY; lift = m.lift;
            }
            /// <summary>Hệ thân -> thế giới. Lưng uốn được vì hông và ngực quay riêng.</summary>
            public V W(double x, double y, double z)
            {
                z -= pz; double Y = y * cr - z * sr, Z = y * sr + z * cr, X = (x * cp - Z * sp) * iq; Z = x * sp + Z * cp; Y *= iq; double a = L(yh, yc, Sm(-10, 9, x)), c = Cos(a), s = Sin(a);
                return new V(X * c - Y * s, X * s + Y * c, (Z + pz) * sq + lift);
            }
        }
        void Home(int i, out double x, out double y)
        {
            double s = i % 2 == 1 ? -1 : 1, sit = p(J.sit), q = p(J.lie);
            if (i < 2) { x = L(8.6 + 10 * Math.Max(0, p(J.bow)), 13, q); y = s * L(L(5, 4, sit), 4.4, q); } else { x = L(L(-9.4, 3.2, sit), 0, q); y = s * L(L(5.5, 8.2, sit), 9, q); }
        }
        V HomeW(int i) { double x, y; Home(i, out x, out y); double a = L(yh.x + yb.x, yaw, Sm(-10, 9, x)) + spinY; return new V(X + x * Cos(a) - y * Sin(a), Y + x * Sin(a) + y * Cos(a), 0); }
        static V TailBase(Rig f) { return f.W(f.hip.x - 6.5, 0, f.hip.z + 3); }
        static V Mix(V a, V b, double t) { return new V(L(a.x, b.x, t), L(a.y, b.y, t), L(a.z, b.z, t)); }
        /// <summary>Vị trí bàn chân (so với mèo): trộn chân bám đất, chân co trên không và tay đang vung.</summary>
        public V FootPos(int i, Rig f)
        {
            Foot t = feet[i]; double s = i % 2 == 1 ? -1 : 1, a = Cl(p(J.air), 0, 1); V q = new V(t.x - X, t.y - Y, t.z + 3.2);
            if (a > .002) { V b = i < 2 ? f.ch : f.hip; q = Mix(q, f.W(b.x + (i < 2 ? 5 : 1), s * 5.5, b.z - 10), a); }
            if (i < 2) { double m = Cl(p(J.a0 + i), 0, 1); if (m > .002) { V c = f.W(p(J.ax0 + i), p(J.ay0 + i), p(J.az0 + i)); c.z = Math.Max(3, c.z); q = Mix(q, c, m); } }
            return q;
        }

        // ---- điều khiển ----
        public void Play(string n) { Play(n, 0, false); }
        public void Play(string n, double ang) { Play(n, ang, true); }
        void Play(string n, double ang, bool has)
        {
            Act C = Get(n); if (C == null) return; if (C.hold) { hold = n; act = null; go = false; return; }
            Act cur = Get(act); if (cur != null && ct < cur.d * .68 && cur.turn && C.turn) { nextAct = n; nextAng = ang; nextHas = has; return; }
            if (act == "roll" && n == "roll" && ct < .6) return;
            yaw += spinY; yh.x += spinY; P[(int)J.rol].x += Arc(spinR); spinY = spinR = 0; hold = ""; act = n; ct = 0; hit = false; face = ang; hasFace = has; idle = Math.Min(idle, 1);
        }
        public void Wake() { pointer = true; if (p(J.lie) > .6 && act != "stretch") Play("stretch"); hold = ""; }
        public bool Asleep { get { return p(J.lie) > .6; } }
        public bool Calm { get { return act == null && v == 0 && idle > 3 && yplay <= 0 && !drag && Math.Abs(yvx) + Math.Abs(yvy) < 4; } }
        void Puff(double x, double y, double r) { fx.Add(new Fx { x = x, y = y, r = r, l = 1 }); }

        /// <summary>Tốc độ đuổi con trỏ: 1 = bình thường. Khi đang chạy thì thời gian của mèo trôi nhanh hơn, nên chân, cua và phanh vẫn khớp nhau.</summary>
        public double speed = 1;
        /// <summary>true = chó: đuôi ngắn, dày, cuộn trên lưng và biết vẫy.</summary>
        public bool dog; double wag, wagPh;
        /// <summary>Chạy mô phỏng thêm dt giây, chia nhỏ 120 bước mỗi giây để lò xo ổn định.</summary>
        public void Tick(double dt) { if (go && (drag || yplay <= 0)) dt *= speed; int n = Math.Max(1, (int)Math.Ceiling(dt * 120)); for (int i = 0; i < n; i++) Sim(dt / n); }

        void Sim(double dt)
        {
            t += dt; Act C = Get(act); q.Reset();
            if (C != null)
            {
                C.f(ct / C.d, q);
                if (C.hitAt >= 0 && !hit && ct >= C.hitAt * C.d)
                {
                    hit = true; P[(int)J.sq].v -= C.hitMask != 0 ? 1.5 : 5;
                    for (int i = 0; i < 2; i++) if ((C.hitMask & 1 << i) != 0) { V f = FootPos(i, new Rig(this)); fx.Add(new Fx { ring = true, x = X + f.x, y = Y + f.y, l = 1 }); }
                    if (C.hitMask == 0) for (int i = 0; i < 5; i++) { double a = (random() - .5) * 26, b2 = (random() - .5) * 14; Puff(X + a, Y + b2, 2 + random() * 2); }
                }
                ct += dt;
                if (ct >= C.d) { act = null; spinY = spinR = 0; q.spinY = q.spinR = 0; if (nextAct != null) { string n = nextAct; nextAct = null; Play(n, nextAng, nextHas); } }
            }
            spinY = act != null ? q.spinY : 0; spinR = act != null ? q.spinR : 0; lift = q.lift;
            double bw = w / k, bh = h / (k * SE);
            // --- cuộn len: lăn, nảy cạnh, sợi len kéo theo
            if (yarnOn)
            {
                if (!drag)
                {
                    yx += yvx * dt; yy += yvy * dt; double f = Math.Exp(-dt * 1.7); yvx *= f; yvy *= f; double top = desktop ? 24 : bh * .42;
                    if (yx < 9 || yx > bw - 9) { yvx *= -.7; yx = Cl(yx, 9, bw - 9); } if (yy < top || yy > bh - 18) { yvy *= -.7; yy = Cl(yy, top, bh - 18); }
                }
                ya += yvx * dt / 7; double px = yx + 5, py = yy + 10; foreach (double[] a in thread) { double ddx = a[0] - px, ddy = a[1] - py, dd = Hyp(ddx, ddy); if (dd > 3.1) { a[0] = px + ddx / dd * 3.1; a[1] = py + ddy / dd * 3.1; } px = a[0]; py = a[1]; }
            }
            // --- đích đến
            double gx, gy, stop = 21, start = 33;
            if (yarnOn && yplay > 0)
            {
                yplay -= dt; double ex = yx - X, ey = yy - Y, ed = Hyp(ex, ey); if (ed == 0) ed = 1; gx = yx; gy = yy; stop = 23; start = 29;
                if (ed < 31 && act == null && !drag && Hyp(yvx, yvy) < 120) { Play(random() < .4 ? "both" : random() < .5 ? "pawL" : "pawR", Math.Atan2(ey, ex)); yhit = .5 * Get(act).d; }
                if (drag && ed < 34 && act == null && random() < dt * 2.4) Play("both", Math.Atan2(ey, ex));
            }
            else
            {
                gx = Tx / k; gy = (Ty + k * 9) / (k * SE);
                if (desktop)
                {   // trên màn hình thật: ngồi CẠNH con trỏ, không che thứ bạn đang bấm
                    if (X < gx - 10) side = -1; else if (X > gx + 10) side = 1; if (gx + side * 27 < 16) side = 1; else if (gx + side * 27 > bw - 16) side = -1; gx += side * 27; gy = (Ty - k * 5) / (k * SE); stop = 5; start = 17; // đứng cao hơn con trỏ một chút để mặt quay về phía bạn
                }
            }
            if (yhit > 0 && (yhit -= dt) <= 0) { double a = Math.Atan2(yy - Y, yx - X) + (random() - .5) * .9, s = 130 + random() * 90; yvx += Cos(a) * s; yvy += Sin(a) * s; yplay = Math.Max(yplay, 2.5); }
            double lo = desktop ? 14 : bh * .55; gx = Cl(gx, desktop ? 14 : 20, bw - (desktop ? 14 : 20)); gy = Cl(gy, desktop ? 16 : bh * .57, bh - 5);
            double dx = gx - X, dy = gy - Y, dist = Hyp(dx, dy); go = act == null && hold == "" && p(J.lie) < .35 && dist > (go ? stop : start);
            double head = yaw, vd = 0;
            if (go) { idle = 0; head = Math.Atan2(dy, dx); vd = Cl((dist - stop + 4) * 4, 26, desktop ? 270 + 330 * Sm(120, 420, dist) : 270); }
            else { idle += dt; if (hasFace && act != null) head = face; else if (act != null ? !(C != null && C.turn) : idle > .45) head = Cos(yaw) >= 0 ? .95 : PI - .95; }
            double er = Arc(head - yaw); if (go) vd *= Math.Pow(Math.Max(0, Cos(er * .9)), 1.4);
            v += Cl((vd - v) * 9, desktop ? -2600 : -1100, desktop ? 1150 : 780) * dt; if (vd == 0 && v < 1.5) v = 0;
            double rt = Cl(er * 9.5, -11, 11); om += Cl((rt - om) * 28, -150, 150) * dt; yaw += om * dt;
            X = Cl(X + Cos(yaw) * v * dt, 14, bw - 14); Y = Cl(Y + Sin(yaw) * v * dt, lo, bh - 3);
            // --- hông theo sau ngực; nằm thì cuộn người
            yh.Step(yaw, 15, .92, dt); if (p(J.lie) < .1) lieSide = Cos(yaw) >= 0 ? -1 : 1; yb.Step(lieSide * 1.15 * p(J.lie) * (hold == "sleep" || p(J.lie) > .3 ? 1 : 0), 7, .95, dt);
            // --- nghỉ: ngồi, liếm chân, ngủ
            bool busy = act != null || go, sleepy = hold == "sleep" || !busy && hold != "sit" && idle > (desktop ? 25 : 10), sit = !sleepy && (hold == "sit" || C != null && C.sit || act == null && !go && idle > 1.5);
            if (sit && act == null && idle > nextIdle + 2) { nextIdle = idle + 3 + random() * 3; if (random() < .5) Play("lick"); else { sx = (random() - .5) * 1.3; sy = random() * .3; sac = 1; } }
            if (!sit || act != null) nextIdle = Math.Max(2, idle); sac = Math.Max(0, sac - dt * .8);
            // --- nhịp chân: đi -> chạy -> phi nước đại
            double run = Sm(95, 215, v), dash = desktop ? Sm(260, 600, v) : 0, mv = Sm(2, 40, v), str = L(27, 74, run) + 70 * dash, fr = v / str, duty = L(L(.62, .4, run), .24, dash);
            double[] off = { L(.25, .5, run), L(.75, .63, run), 0, L(.5, .12, run) };
            ph = (ph + fr * dt) % 1; double vx = Cos(yaw) * v, vy = Sin(yaw) * v; bool air = p(J.air) > .4; int moving = 0; foreach (Foot f in feet) if (f.s >= 0) moving++;
            double[] errs = new double[4]; double emax = 0; for (int i = 0; i < 4; i++) { V a = HomeW(i); errs[i] = Hyp(a.x - feet[i].x, a.y - feet[i].y); emax = Math.Max(emax, errs[i]); }
            for (int i = 0; i < 4; i++)
            {
                Foot f = feet[i]; V hm = HomeW(i); if (air) { f.x = hm.x; f.y = hm.y; f.z = 0; f.s = -1; continue; }
                if (f.s < 0)
                {
                    double lf = ((ph - off[i]) % 1 + 1) % 1; Foot o = feet[3 - i]; bool up = false;
                    if (v > 8) { if (lf >= duty) { up = true; f.d = Cl((1 - duty) / fr, .09, .24); f.h = L(4.2, 6.5, run); } else if (errs[i] > 18 + 6 * dash) { up = true; f.d = .1; f.h = 4; } }
                    else if (errs[i] > 3.2 && (moving == 0 || o.s >= 0 && o.s < .35 && moving < 2) && errs[i] >= emax * .6) { up = true; f.d = errs[i] > 11 ? .13 : .19; f.h = L(3.6, 1.4, p(J.lie)); moving++; }
                    if (up) { f.s = 0; f.fx = f.x; f.fy = f.y; }
                }
                if (f.s >= 0)
                {
                    f.s += dt / f.d; double u = Math.Min(1, f.s), e = u * u * u * (u * (u * 6 - 15) + 10), left = (1 - u) * f.d, ld = v > 8 ? left + duty / Math.Max(fr, .1) * .5 : left, tx = hm.x + vx * ld, ty = hm.y + vy * ld;
                    f.x = L(f.fx, tx, e); f.y = L(f.fy, ty, e); f.z = Math.Pow(Math.Max(0, Sin(PI * u)), 1.3) * f.h;
                    if (f.s >= 1) { f.s = -1; f.z = 0; f.x = tx; f.y = ty; if (run > .5 && i > 1 && random() < .7) Puff(f.x - Cos(yaw) * 3, f.y, 1.6 + random() * 1.8); P[(int)J.bob].v -= L(2, 9, run); }
                }
            }
            // --- đích của lò xo
            double s1 = TAU * ph, acc = (v - pv) / dt; pv = v;
            q[J.sit] = sit ? 1 : 0; q[J.lie] = sleepy ? 1 : 0; q[J.bob] = mv * L(-.8 * Cos(2 * s1), 3.4 * Cos(s1 - TAU * .45), run); q[J.ext] = mv * L(.4 * Sin(s1 * 2), 3.6 * Cos(s1 - TAU * .44), run);
            q[J.pit] += run * .17 * Sin(s1 - TAU * .1) + Cl(acc * .00022, -.16, .13); q[J.rol] += Cl(-om * v * .00035, -.24, .24);
            double lk = go ? er * .45 : 0, ly = 0, lp = 0;
            if (act == null && !sleepy && !go)
            {
                double hxs = X * k, hys = (Y * SE - 34) * k, ex = (pointer ? Tx : hxs + 60 * Cos(yaw)) - hxs, ey = (pointer ? Ty : hys + 20) - hys, near = Sm(6, 34, Hyp(ex, ey) / k), a = Arc(Math.Atan2(ey + 18 * k, ex) - yaw);
                ly = Cl(a, -.95, .95) * near; lp = Cl(-(ey - 10 * k) / (desktop ? 72 * k : 260), -.28, .42) * near; if (sac > 0) { ly = sx; lp = sy; }
            }
            q[J.hy] += lk + ly + (sleepy ? -lieSide * .35 : 0) - Cl(om * .012, -.12, .12); q[J.hp] += lp + (sleepy ? -.14 : 0) - q[J.pit] * .75 + run * .08; q[J.hr] += Cl(om * .018, -.16, .16) + (sleepy ? lieSide * .18 : 0);
            if (sleepy) q[J.lid] = 1; if (q[J.lid] == 0) { blink -= dt; if (blink < .13) q[J.lid] = 1; if (blink < 0) blink = random() < .2 ? .32 : 2 + random() * 3.5; }
            double hzv = P[(int)J.bob].v * .004 + P[(int)J.hz].v * .006, eb = q.ear - Math.Min(v, 330) * .0011 - hzv + (sleepy ? -.12 : 0);
            q[J.earL] = eb + (Sin(t * .9) > .985 ? .5 * Sin(t * 46) : 0); q[J.earR] = eb + (Sin(t * .7 + 2) > .988 ? .5 * Sin(t * 46) : 0);
            q[J.hx] = -Cl(acc * .0016, -1.6, 1.6); q[J.hz] = -q[J.bob] * .55; double ge = desktop ? 60 * k : 180; q[J.gx] = pointer ? Cl((Tx - X * k) / ge, -1, 1) : 0; q[J.gy] = pointer ? Cl((Ty - (Y * SE - 34) * k) / ge, -1, 1) : 0;
            foreach (KeyValuePair<J, double[]> z in Tune) P[(int)z.Key].Step(q[z.Key], z.Value[0], z.Value[1], dt);
            // --- đuôi: chuỗi đốt có quán tính, đốt càng xa càng trễ
            V b = TailBase(new Rig(this)); double lie = p(J.lie), si = p(J.sit), yb0 = yh.x + yb.x + spinY; tail[0].x = X + b.x; tail[0].y = Y + b.y; tail[0].z = b.z;
            double ea = L(L(.5 + p(J.tup) * .7 - run * .45, -.1, si), -.35, lie), TS = dog ? 1.72 : Meo.TS;
            // chó vẫy đuôi: chạy hoặc được cưng thì vẫy nhanh, ngồi lâu thì chậm lại, ngủ thì thôi
            double glad = sleepy ? 0 : Math.Max(p(J.heart), act != null ? .7 : go ? .55 : idle < 4 ? .75 : .22); wag += (glad - wag) * Math.Min(1, dt * 3); wagPh += dt * (4 + 15 * wag); if (dog) ea = L(L(1.02 + p(J.tup) * .2 - run * .45, .28 + Sin(wagPh) * (.08 + .5 * wag), si), .85, lie);
            for (int i = 1; i <= TN; i++)
            {
                double u = i / (double)TN; TailJoint a = tail[i], o = tail[i - 1]; double wv = Sin(t * 2.3 - u * 3.4), s6 = Sm(.6, 1, u); if (!dog) ea += L(L(.078 - .11 * s6 * 2.2 * (1 - run * .5) + wv * .03, .012 + .05 * s6, si), .004, lie);
                if (dog) ea += L(.168, .092, si * (1 - lie)); double bb = dog ? yb0 + PI + lieSide * L(.3, 1.35, si * (1 - lie)) + Sin(wagPh - u * 1.1) * (.1 + .5 * wag) * (.45 + .55 * u) : yb0 + PI + wv * L(.32, .14, mv) * (1 - lie) * u * 1.3 + Sin(s1 - u * 3) * .25 * run * u + lieSide * (si * 3.3 * u * (1 - lie) * (1 - mv) + lie * 3.1 * u), ce = Cos(ea), W0 = L(40, dog ? 24 : 13, Math.Pow(u, .7)), Z0 = L(.9, .55, u);
                double ax = o.x + Cos(bb) * ce * TS, ay = o.y + Sin(bb) * ce * TS, az = Math.Max(2.6, o.z + Sin(ea) * TS), kv = 1 - u * .35;
                a.vx += (W0 * W0 * (ax - a.x) - 2 * Z0 * W0 * (a.vx - vx * kv)) * dt; a.vy += (W0 * W0 * (ay - a.y) - 2 * Z0 * W0 * (a.vy - vy * kv)) * dt; a.vz += (W0 * W0 * (az - a.z) - 2 * Z0 * W0 * a.vz) * dt;
                double nx = a.x + a.vx * dt, ny = a.y + a.vy * dt, nz = Math.Max(2.4, a.z + a.vz * dt), dd = Math.Sqrt((nx - o.x) * (nx - o.x) + (ny - o.y) * (ny - o.y) + (nz - o.z) * (nz - o.z)); if (dd == 0) dd = 1; double r = TS / dd;
                a.x = o.x + (nx - o.x) * r; a.y = o.y + (ny - o.y) * r; a.z = Math.Max(2.4, o.z + (nz - o.z) * r);
            }
            foreach (Fx f in fx) { f.l -= dt * (f.ring ? 4.2 : 2.1); f.z += dt * 7; } while (fx.Count > 0 && fx[0].l <= 0) fx.RemoveAt(0);
        }
    }
}
