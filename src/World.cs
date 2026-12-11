using System;
using System.Collections.Generic;
using System.Drawing;

namespace KMR1
{
    class Car
    {
        public float X, Y;
        public float Angle;
        public float Speed;
        public float MaxSpeed;
        public int Kind;            // 0 sedan, 1 hatch, 2 van, 3 taxi
        public float Len, Wid;
        public Color Body;
        public Color BodyDark;
        public Color Roof;
        public readonly List<PointF> Path = new List<PointF>();
        public int NodeI, NodeJ;    // node the car is driving toward
        public int Dir;             // 0 E, 1 S, 2 W, 3 N
        public float Bob;
    }

    partial class World
    {
        public const int N = 7;
        public const float CellSz = 360f;
        public const float Margin = 160f;
        public const float RoadHalf = 46f;
        public const float Sidewalk = 20f;
        public const float LaneOff = 21f;
        public const float Size = Margin * 2f + (N - 1) * CellSz;

        public static readonly float[] DX = { 1, 0, -1, 0 };
        public static readonly float[] DY = { 0, 1, 0, -1 };

        public Bitmap Ground;
        public Bitmap Mini;
        public readonly List<RectangleF> Solids = new List<RectangleF>();
        public readonly List<Car> Cars = new List<Car>();
        public float Time;
        public readonly int StartI = 3, StartJ = 2;
        public float StartX, StartY;

        readonly Random rng = new Random(20260112);

        public World()
        {
            BuildStatic();
            SpawnTraffic(52);
            StartX = Margin + 3 * CellSz + RoadHalf + 14;
            StartY = Margin + 2 * CellSz + RoadHalf + 14;
        }

        public static PointF Node(int i, int j)
        {
            return new PointF(Margin + i * CellSz, Margin + j * CellSz);
        }

        public static PointF Entry(int dir, PointF c)
        {
            switch (dir)
            {
                case 0: return new PointF(c.X - RoadHalf, c.Y + LaneOff);
                case 1: return new PointF(c.X - LaneOff, c.Y - RoadHalf);
                case 2: return new PointF(c.X + RoadHalf, c.Y - LaneOff);
                default: return new PointF(c.X + LaneOff, c.Y + RoadHalf);
            }
        }

        public static PointF Exit(int dir, PointF c)
        {
            switch (dir)
            {
                case 0: return new PointF(c.X + RoadHalf, c.Y + LaneOff);
                case 1: return new PointF(c.X - LaneOff, c.Y + RoadHalf);
                case 2: return new PointF(c.X - RoadHalf, c.Y - LaneOff);
                default: return new PointF(c.X + LaneOff, c.Y - RoadHalf);
            }
        }

        public static float DirAngle(int dir)
        {
            switch (dir) { case 0: return 0f; case 1: return (float)(Math.PI / 2); case 2: return (float)Math.PI; default: return (float)(-Math.PI / 2); }
        }

        public void LightState(int ni, int nj, out bool nsGreen, out bool nsYellow, out bool ewGreen, out bool ewYellow)
        {
            float off = ((ni * 3 + nj * 5) % 4) * 0.8f;
            float ph = (Time + off) % 16f;
            nsGreen = ph < 6.6f;
            nsYellow = ph >= 6.6f && ph < 8f;
            ewGreen = ph >= 8f && ph < 14.6f;
            ewYellow = ph >= 14.6f;
        }

        public bool GreenFor(int dir, int ni, int nj)
        {
            bool nsG, nsY, ewG, ewY;
            LightState(ni, nj, out nsG, out nsY, out ewG, out ewY);
            if (dir == 1 || dir == 3) return nsG || nsY;
            return ewG || ewY;
        }

        // ---------- traffic ----------

        void SpawnTraffic(int count)
        {
            for (int n = 0; n < count; n++)
            {
                for (int tries = 0; tries < 30; tries++)
                {
                    int i = rng.Next(N), j = rng.Next(N);
                    int dir = rng.Next(4);
                    int ni = i + (int)DX[dir], nj = j + (int)DY[dir];
                    if (ni < 0 || nj < 0 || ni >= N || nj >= N) continue;
                    PointF a = Exit(dir, Node(i, j));
                    PointF b = Entry(dir, Node(ni, nj));
                    float t = 0.1f + (float)rng.NextDouble() * 0.8f;
                    float x = U.Lerp(a.X, b.X, t);
                    float y = U.Lerp(a.Y, b.Y, t);
                    bool tooClose = false;
                    for (int k = 0; k < Cars.Count; k++)
                        if (U.Dist(x, y, Cars[k].X, Cars[k].Y) < 55f) { tooClose = true; break; }
                    if (tooClose) continue;
                    Car c = new Car();
                    c.X = x; c.Y = y;
                    c.Angle = DirAngle(dir);
                    c.Dir = dir;
                    c.NodeI = ni; c.NodeJ = nj;
                    c.MaxSpeed = 100f + (float)rng.NextDouble() * 70f;
                    c.Speed = c.MaxSpeed;
                    c.Kind = rng.Next(0, 4);
                    c.Body = PickCarColor();
                    c.BodyDark = U.Shade(c.Body, 0.72f);
                    c.Roof = U.Mix(c.Body, Color.White, 0.28f);
                    c.Bob = (float)rng.NextDouble() * 10f;
                    if (c.Kind == 1) { c.Len = 38f; c.Wid = 21f; }
                    else if (c.Kind == 2) { c.Len = 58f; c.Wid = 25f; }
                    else { c.Len = 47f; c.Wid = 22f; }
                    if (c.Kind == 3) { c.Body = U.C(238, 196, 74); c.BodyDark = U.C(196, 152, 42); c.Roof = U.C(250, 220, 120); }
                    Cars.Add(c);
                    break;
                }
            }
        }

        Color PickCarColor()
        {
            Color[] pal = {
                U.C(228,230,234), U.C(52,58,66), U.C(177,64,58), U.C(56,96,150),
                U.C(120,130,140), U.C(72,110,86), U.C(198,160,68), U.C(96,72,140),
                U.C(150,152,156), U.C(38,44,50), U.C(200,120,60), U.C(70,140,150)
            };
            return pal[rng.Next(pal.Length)];
        }

        void ExtendPath(Car car)
        {
            PointF node = Node(car.NodeI, car.NodeJ);
            PointF entry = Entry(car.Dir, node);
            car.Path.Add(entry);

            int[] opts = new int[3];
            float[] wts = new float[3];
            int cnt = 0;
            for (int k = -1; k <= 1; k++)
            {
                int nd = (car.Dir + k + 4) % 4;
                int ni = car.NodeI + (int)DX[nd], nj = car.NodeJ + (int)DY[nd];
                if (ni < 0 || nj < 0 || ni >= N || nj >= N) continue;
                opts[cnt] = nd;
                wts[cnt] = (k == 0) ? 0.55f : (k < 0 ? 0.25f : 0.20f);
                cnt++;
            }
            if (cnt == 0) { car.Path.Clear(); car.NodeI = N / 2; car.NodeJ = N / 2; ExtendPath(car); return; }

            float total = 0; for (int k = 0; k < cnt; k++) total += wts[k];
            float r = (float)rng.NextDouble() * total;
            int choice = opts[cnt - 1];
            for (int k = 0; k < cnt; k++) { r -= wts[k]; if (r <= 0) { choice = opts[k]; break; } }

            PointF exit = Exit(choice, node);
            if (choice == car.Dir)
            {
                car.Path.Add(exit);
            }
            else
            {
                float len = 44f;
                PointF c1 = new PointF(entry.X + DX[car.Dir] * len, entry.Y + DY[car.Dir] * len);
                PointF c2 = new PointF(exit.X - DX[choice] * len, exit.Y - DY[choice] * len);
                int steps = 6;
                for (int s = 1; s <= steps; s++)
                    car.Path.Add(U.Cubic(entry, c1, c2, exit, s / (float)steps));
            }
            car.NodeI += (int)DX[choice];
            car.NodeJ += (int)DY[choice];
            car.Dir = choice;
        }

        public void Update(float dt)
        {
            if (dt > 0.06f) dt = 0.06f;
            Time += dt;

            for (int i = 0; i < Cars.Count; i++)
            {
                Car car = Cars[i];
                if (car.Path.Count == 0) ExtendPath(car);

                PointF tgt = car.Path[0];
                float d = U.Dist(car.X, car.Y, tgt.X, tgt.Y);
                if (d < 6f)
                {
                    car.Path.RemoveAt(0);
                    if (car.Path.Count == 0) ExtendPath(car);
                    tgt = car.Path[0];
                }

                float desired = car.MaxSpeed;

                // red light
                PointF nn = Node(car.NodeI, car.NodeJ);
                float dn = U.Dist(car.X, car.Y, nn.X, nn.Y);
                if (dn < 92f && dn > 46f && !GreenFor(car.Dir, car.NodeI, car.NodeJ)) desired = 0f;

                // car ahead
                float fx = (float)Math.Cos(car.Angle), fy = (float)Math.Sin(car.Angle);
                for (int k = 0; k < Cars.Count; k++)
                {
                    if (k == i) continue;
                    Car o = Cars[k];
                    float dx = o.X - car.X, dy = o.Y - car.Y;
                    float d2 = dx * dx + dy * dy;
                    if (d2 > 120f * 120f || d2 < 1f) continue;
                    float dd = (float)Math.Sqrt(d2);
                    float fwd = (dx * fx + dy * fy) / dd;
                    float lat = Math.Abs(-dx * fy + dy * fx);
                    if (fwd < 0.82f || lat > 26f) continue;
                    float gap = dd - (car.Len + o.Len) * 0.5f - 5f;
                    float lim;
                    if (gap < 8f) lim = 0f;
                    else if (gap < 70f) lim = car.MaxSpeed * (gap / 70f);
                    else lim = car.MaxSpeed;
                    if (lim < desired) desired = lim;
                }

                if (desired < car.Speed) car.Speed = Math.Max(desired, car.Speed - 300f * dt);
                else car.Speed = Math.Min(desired, car.Speed + 95f * dt);

                float ta = U.AngleTo(car.X, car.Y, tgt.X, tgt.Y);
                car.Angle = U.RotToward(car.Angle, ta, 7.0f * dt);

                car.X += (float)Math.Cos(car.Angle) * car.Speed * dt;
                car.Y += (float)Math.Sin(car.Angle) * car.Speed * dt;

                if (car.X < -200 || car.Y < -200 || car.X > Size + 200 || car.Y > Size + 200)
                {
                    car.X = Size * 0.5f; car.Y = Size * 0.5f;
                    car.Path.Clear();
                    car.NodeI = 3; car.NodeJ = 3; car.Dir = 0;
                }
            }
        }

        // ---------- collision ----------

        public bool Blocked(float x, float y, float r)
        {
            if (x < 30 || y < 30 || x > Size - 30 || y > Size - 30) return true;
            for (int i = 0; i < Solids.Count; i++)
            {
                RectangleF b = Solids[i];
                float cx = U.Clamp(x, b.Left, b.Right);
                float cy = U.Clamp(y, b.Top, b.Bottom);
                float dx = x - cx, dy = y - cy;
                if (dx * dx + dy * dy < r * r) return true;
            }
            return false;
        }
    }
}
