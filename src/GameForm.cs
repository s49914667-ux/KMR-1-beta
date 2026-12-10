using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace KMR1
{
    class Dust
    {
        public float X, Y, VX, VY, Life, Max, Size;
        public Color Col;
    }

    partial class GameForm : Form
    {
        public const int VW = 1280, VH = 720;
        const float WalkSpeed = 168f, RunSpeed = 336f;

        enum St { Splash, Menu, Play, Pause }

        Bitmap frame;
        Bitmap vignette;
        World world;
        readonly Timer timer = new Timer();
        readonly Stopwatch clock = Stopwatch.StartNew();

        St state = St.Splash;
        float time, stateT, splashT;
        float lastT;
        float fps;
        int frameCount;
        float fpsT;

        float camX, camY;
        float px, py, pvx, pvy, pAng = (float)(Math.PI / 2), pPhase;
        bool pMoving, pRun;
        float dustT;
        float fadeIn;

        readonly HashSet<Keys> keys = new HashSet<Keys>();
        float mx, my;
        bool fullscreen;

        readonly List<Dust> dust = new List<Dust>();

        UiButton btnPlay, btnQuit, btnResume, btnMenu, btnQuit2;
        Font fHud, fHudSmall, fCaption, fVersion, fMini, fBrand;

        public GameForm()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Text = "КМР 1 (2D) · v-10122026";
            ClientSize = new Size(VW, VH);
            MinimumSize = new Size(960, 580);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.Black;
            DoubleBuffered = true;
            KeyPreview = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch (Exception) { }

            frame = new Bitmap(VW, VH, PixelFormat.Format32bppPArgb);
            vignette = MakeVignette();

            fHud = new Font("Segoe UI", 16f, FontStyle.Regular, GraphicsUnit.Pixel);
            fHudSmall = new Font("Segoe UI", 13.5f, FontStyle.Regular, GraphicsUnit.Pixel);
            fCaption = new Font("Segoe UI", 12.5f, FontStyle.Bold, GraphicsUnit.Pixel);
            fVersion = new Font("Segoe UI", 12.5f, FontStyle.Regular, GraphicsUnit.Pixel);
            fMini = new Font("Segoe UI", 11f, FontStyle.Bold, GraphicsUnit.Pixel);
            fBrand = new Font("Segoe UI", 23f, FontStyle.Bold, GraphicsUnit.Pixel);

            world = new World();

            btnPlay = new UiButton(new RectangleF(490, 424, 300, 68), "ИГРАТЬ", true);
            btnQuit = new UiButton(new RectangleF(540, 512, 200, 54), "ВЫХОД", false);
            btnResume = new UiButton(new RectangleF(490, 356, 300, 62), "ПРОДОЛЖИТЬ", true);
            btnMenu = new UiButton(new RectangleF(490, 432, 300, 54), "ГЛАВНОЕ МЕНЮ", false);
            btnQuit2 = new UiButton(new RectangleF(490, 498, 300, 54), "ВЫХОД", false);

            camX = world.StartX;
            camY = world.StartY;
            ClampCam();

            timer.Interval = 15;
            timer.Tick += Loop;
            timer.Start();
        }

        static Bitmap MakeVignette()
        {
            Bitmap bmp = new Bitmap(VW, VH, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath p = new GraphicsPath())
                {
                    p.AddEllipse(-VW * 0.22f, -VH * 0.30f, VW * 1.44f, VH * 1.6f);
                    using (PathGradientBrush pg = new PathGradientBrush(p))
                    {
                        pg.CenterColor = Color.FromArgb(0, 0, 2, 8);
                        pg.SurroundColors = new Color[] { Color.FromArgb(120, 0, 2, 8) };
                        pg.CenterPoint = new PointF(VW / 2f, VH / 2f);
                        g.FillPath(pg, p);
                    }
                }
            }
            return bmp;
        }

        // ---------------- loop ----------------

        void Loop(object sender, EventArgs e)
        {
            float now = (float)clock.Elapsed.TotalSeconds;
            float dt = now - lastT;
            lastT = now;
            if (dt < 0f) dt = 0f;
            if (dt > 0.08f) dt = 0.08f;
            time += dt;
            Update(dt);

            frameCount++;
            fpsT += dt;
            if (fpsT >= 0.5f)
            {
                fps = frameCount / fpsT;
                frameCount = 0;
                fpsT = 0f;
            }
            Invalidate();
        }

        void Update(float dt)
        {
            stateT += dt;

            if (state == St.Splash)
            {
                splashT += dt;
                if (splashT > 3.15f)
                {
                    state = St.Menu;
                    stateT = 0f;
                }
                return;
            }

            if (state == St.Menu)
            {
                world.Update(dt);
                float a = time * 0.055f;
                camX = World.Size * 0.5f + (float)Math.Cos(a) * 560f;
                camY = World.Size * 0.5f + (float)Math.Sin(a * 0.83f) * 430f;
                ClampCam();
                UpdateHover();
                return;
            }

            if (state == St.Play)
            {
                if (fadeIn > 0f) fadeIn = Math.Max(0f, fadeIn - dt * 2.4f);
                UpdatePlayer(dt);
                world.Update(dt);
                UpdateDust(dt);
                float tx = px + pvx * 0.16f;
                float ty = py + pvy * 0.16f;
                camX = U.Lerp(camX, tx, Math.Min(1f, dt * 7.5f));
                camY = U.Lerp(camY, ty, Math.Min(1f, dt * 7.5f));
                ClampCam();
                return;
            }
        }

        void ClampCam()
        {
            camX = U.Clamp(camX, VW / 2f, World.Size - VW / 2f);
            camY = U.Clamp(camY, VH / 2f, World.Size - VH / 2f);
        }

        bool K(Keys k) { return keys.Contains(k); }

        void UpdatePlayer(float dt)
        {
            float ax = 0f, ay = 0f;
            if (K(Keys.A) || K(Keys.Left)) ax -= 1f;
            if (K(Keys.D) || K(Keys.Right)) ax += 1f;
            if (K(Keys.W) || K(Keys.Up)) ay -= 1f;
            if (K(Keys.S) || K(Keys.Down)) ay += 1f;
            bool run = K(Keys.ShiftKey) || K(Keys.LShiftKey) || K(Keys.RShiftKey);

            float len = (float)Math.Sqrt(ax * ax + ay * ay);
            float speed = run ? RunSpeed : WalkSpeed;
            float dvx = 0f, dvy = 0f;
            if (len > 0.001f)
            {
                dvx = ax / len * speed;
                dvy = ay / len * speed;
            }
            float accel = len > 0f ? 13f : 17f;
            pvx = U.Lerp(pvx, dvx, Math.Min(1f, dt * accel));
            pvy = U.Lerp(pvy, dvy, Math.Min(1f, dt * accel));

            float v = (float)Math.Sqrt(pvx * pvx + pvy * pvy);
            pMoving = v > 10f;
            pRun = v > WalkSpeed * 1.12f;

            if (pMoving)
            {
                pAng = U.RotToward(pAng, (float)Math.Atan2(pvy, pvx), dt * 15f);
                pPhase += dt * (v / (run ? 21f : 25f)) * 6.4f;
            }

            float nx = px + pvx * dt;
            float ny = py + pvy * dt;
            float stepLen = Math.Max(Math.Abs(nx - px), Math.Abs(ny - py));
            int steps = 1 + (int)(stepLen / 6f);
            if (steps > 10) steps = 10;
            float sx = (nx - px) / steps;
            float sy = (ny - py) / steps;
            for (int s = 0; s < steps; s++)
            {
                if (!world.Blocked(px + sx, py, 13f)) px += sx; else pvx *= 0.15f;
                if (!world.Blocked(px, py + sy, 13f)) py += sy; else pvy *= 0.15f;
            }
            float ox = px, oy = py;
            PushFromCars();
            if (world.Blocked(px, py, 13f)) { px = ox; py = oy; }

            dustT -= dt;
            if (pRun && dustT <= 0f)
            {
                dustT = 0.055f;
                for (int i = 0; i < 2; i++)
                {
                    Dust d = new Dust();
                    d.X = px - (float)Math.Cos(pAng) * 8f + (float)(U.Rng.NextDouble() - 0.5) * 10f;
                    d.Y = py - (float)Math.Sin(pAng) * 8f + (float)(U.Rng.NextDouble() - 0.5) * 10f;
                    d.VX = -pvx * 0.10f + (float)(U.Rng.NextDouble() - 0.5) * 16f;
                    d.VY = -pvy * 0.10f + (float)(U.Rng.NextDouble() - 0.5) * 16f;
                    d.Life = 0.5f; d.Max = 0.5f;
                    d.Size = 4f + (float)U.Rng.NextDouble() * 4f;
                    d.Col = U.C(176, 172, 158);
                    dust.Add(d);
                }
            }
        }

        void PushFromCars()
        {
            for (int i = 0; i < world.Cars.Count; i++)
            {
                Car c = world.Cars[i];
                float dx = px - c.X, dy = py - c.Y;
                if (dx * dx + dy * dy > 70f * 70f) continue;
                float ca = (float)Math.Cos(c.Angle), sa = (float)Math.Sin(c.Angle);
                float lx = dx * ca + dy * sa;
                float ly = -dx * sa + dy * ca;
                float hx = c.Len * 0.5f + 10f, hy = c.Wid * 0.5f + 9f;
                if (Math.Abs(lx) < hx && Math.Abs(ly) < hy)
                {
                    float ox = hx - Math.Abs(lx);
                    float oy = hy - Math.Abs(ly);
                    if (ox < oy) lx += (lx >= 0 ? 1f : -1f) * ox;
                    else ly += (ly >= 0 ? 1f : -1f) * oy;
                    px = c.X + lx * ca - ly * sa;
                    py = c.Y + lx * sa + ly * ca;
                }
            }
        }

        void UpdateDust(float dt)
        {
            for (int i = dust.Count - 1; i >= 0; i--)
            {
                Dust d = dust[i];
                d.Life -= dt;
                if (d.Life <= 0f) { dust.RemoveAt(i); continue; }
                d.X += d.VX * dt;
                d.Y += d.VY * dt;
                d.VX *= 1f - Math.Min(1f, dt * 2.2f);
                d.VY *= 1f - Math.Min(1f, dt * 2.2f);
                d.Size += dt * 7f;
            }
        }

        void StartGame()
        {
            state = St.Play;
            stateT = 0f;
            px = world.StartX;
            py = world.StartY;
            for (int k = 0; k < 120 && world.Blocked(px, py, 15f); k++)
            {
                px += 3f;
                py += 3f;
            }
            pvx = 0f; pvy = 0f;
            pAng = (float)(Math.PI / 2);
            pPhase = 0f;
            camX = px; camY = py;
            ClampCam();
            dust.Clear();
            fadeIn = 1f;
            UpdateHover();
        }

        // ---------------- input ----------------

        void UpdateHover()
        {
            if (state == St.Menu)
            {
                btnPlay.Hot = btnPlay.R.Contains(mx, my);
                btnQuit.Hot = btnQuit.R.Contains(mx, my);
            }
            else if (state == St.Pause)
            {
                btnResume.Hot = btnResume.R.Contains(mx, my);
                btnMenu.Hot = btnMenu.R.Contains(mx, my);
                btnQuit2.Hot = btnQuit2.R.Contains(mx, my);
            }
        }

        void HandleClick()
        {
            if (state == St.Splash)
            {
                if (splashT > 0.4f) { state = St.Menu; stateT = 0f; }
            }
            else if (state == St.Menu)
            {
                if (btnPlay.Hot) StartGame();
                else if (btnQuit.Hot) Close();
            }
            else if (state == St.Pause)
            {
                if (btnResume.Hot) { state = St.Play; stateT = 0f; }
                else if (btnMenu.Hot) { state = St.Menu; stateT = 0f; }
                else if (btnQuit2.Hot) Close();
            }
        }

        PointF ToVirtual(Point p)
        {
            if (ClientSize.Width <= 0 || ClientSize.Height <= 0) return PointF.Empty;
            float s = Math.Min(ClientSize.Width / (float)VW, ClientSize.Height / (float)VH);
            float ox = (ClientSize.Width - VW * s) / 2f;
            float oy = (ClientSize.Height - VH * s) / 2f;
            return new PointF((p.X - ox) / s, (p.Y - oy) / s);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            PointF v = ToVirtual(e.Location);
            mx = v.X; my = v.Y;
            UpdateHover();
            base.OnMouseMove(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                PointF v = ToVirtual(e.Location);
                mx = v.X; my = v.Y;
                UpdateHover();
                HandleClick();
            }
            base.OnMouseDown(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            keys.Add(e.KeyCode);

            if (e.KeyCode == Keys.F11) ToggleFullscreen();

            if (e.KeyCode == Keys.Escape)
            {
                if (state == St.Play) { state = St.Pause; stateT = 0f; }
                else if (state == St.Pause) { state = St.Play; stateT = 0f; }
                else if (state == St.Menu) Close();
                else if (state == St.Splash && splashT > 0.4f) { state = St.Menu; stateT = 0f; }
            }
            else if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                if (state == St.Splash && splashT > 0.4f) { state = St.Menu; stateT = 0f; }
                else if (state == St.Menu) StartGame();
                else if (state == St.Pause) { state = St.Play; stateT = 0f; }
            }
            base.OnKeyDown(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            keys.Remove(e.KeyCode);
            base.OnKeyUp(e);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            keys.Clear();
            if (state == St.Play) { state = St.Pause; stateT = 0f; }
            base.OnDeactivate(e);
        }

        void ToggleFullscreen()
        {
            fullscreen = !fullscreen;
            if (fullscreen)
            {
                WindowState = FormWindowState.Normal;
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Maximized;
            }
            else
            {
                WindowState = FormWindowState.Normal;
                FormBorderStyle = FormBorderStyle.Sizable;
                ClientSize = new Size(VW, VH);
                CenterToScreen();
            }
        }

        // ---------------- captures / diagnostics ----------------

        public void CaptureShots(string dir)
        {
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            state = St.Menu;
            stateT = 0.6f;
            time = 4f;
            camX = World.Size * 0.5f + 180f;
            camY = World.Size * 0.5f - 120f;
            ClampCam();
            for (int i = 0; i < 120; i++) world.Update(0.016f);
            Render();
            frame.Save(Path.Combine(dir, "menu.png"), ImageFormat.Png);

            state = St.Splash;
            splashT = 1.9f;
            Render();
            frame.Save(Path.Combine(dir, "splash.png"), ImageFormat.Png);

            StartGame();
            for (int i = 0; i < 60; i++) Update(0.016f);
            Render();
            frame.Save(Path.Combine(dir, "play.png"), ImageFormat.Png);

            // second play shot after running east for a while
            keys.Add(Keys.D);
            keys.Add(Keys.ShiftKey);
            for (int i = 0; i < 140; i++) Update(0.016f);
            keys.Clear();
            Render();
            frame.Save(Path.Combine(dir, "play2.png"), ImageFormat.Png);

            state = St.Pause;
            Render();
            frame.Save(Path.Combine(dir, "pause.png"), ImageFormat.Png);
        }

        public void RunSim(float seconds, string outFile)
        {
            StartGame();
            int steps = (int)(seconds / 0.016f);
            int stopped = 0, total = 0;
            double sum = 0;
            float minSpeed = 999f;
            for (int i = 0; i < steps; i++)
            {
                Update(0.016f);
                if (i % 20 == 0)
                {
                    for (int k = 0; k < world.Cars.Count; k++)
                    {
                        Car c = world.Cars[k];
                        total++;
                        sum += c.Speed;
                        if (c.Speed < 3f) stopped++;
                        if (c.Speed < minSpeed) minSpeed = c.Speed;
                    }
                }
            }
            Render();
            string png = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(outFile)), "sim.png");
            frame.Save(png, ImageFormat.Png);
            string report = "cars=" + world.Cars.Count + "\r\navgSpeed=" + (sum / Math.Max(1, total)).ToString("0.0") +
                            "\r\nstoppedPct=" + (100.0 * stopped / Math.Max(1, total)).ToString("0.0") +
                            "\r\nminSpeed=" + minSpeed.ToString("0.0") + "\r\n";
            File.WriteAllText(outFile, report);
        }

        public void RunCollisionTest(string outFile)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            int tested = 0, failed = 0, skipped = 0;
            sb.AppendLine("solids=" + world.Solids.Count);
            for (int bi = 0; bi < world.Solids.Count && tested < 64; bi++)
            {
                RectangleF b = world.Solids[bi];
                for (int side = 0; side < 4 && tested < 64; side++)
                {
                    float sx0, sy0;
                    if (side == 0) { sx0 = b.Left - 46; sy0 = b.Top + b.Height / 2; }
                    else if (side == 1) { sx0 = b.Right + 46; sy0 = b.Top + b.Height / 2; }
                    else if (side == 2) { sx0 = b.Left + b.Width / 2; sy0 = b.Top - 46; }
                    else { sx0 = b.Left + b.Width / 2; sy0 = b.Bottom + 46; }
                    if (world.Blocked(sx0, sy0, 13f)) { skipped++; continue; }

                    px = sx0; py = sy0; pvx = 0f; pvy = 0f; pAng = 0f;
                    state = St.Play;
                    keys.Clear();
                    if (side == 0) keys.Add(Keys.D);
                    else if (side == 1) keys.Add(Keys.A);
                    else if (side == 2) keys.Add(Keys.S);
                    else keys.Add(Keys.W);
                    for (int i = 0; i < 130; i++) Update(0.016f);
                    keys.Clear();
                    for (int i = 0; i < 30; i++) Update(0.016f);

                    bool bad = world.Blocked(px, py, 11f);
                    if (side == 0 && px > b.Left - 10f) bad = true;
                    if (side == 1 && px < b.Right + 10f) bad = true;
                    if (side == 2 && py > b.Top - 10f) bad = true;
                    if (side == 3 && py < b.Bottom + 10f) bad = true;
                    tested++;
                    if (bad) failed++;
                    sb.AppendLine("b" + bi + " side" + side + " end=" + px.ToString("0.0") + "," + py.ToString("0.0") +
                                  " rect=" + b.Left.ToString("0.0") + "," + b.Top.ToString("0.0") + "," +
                                  b.Right.ToString("0.0") + "," + b.Bottom.ToString("0.0") + (bad ? "  FAIL" : "  ok"));
                }
            }
            sb.AppendLine("tested=" + tested + " failed=" + failed + " skipped=" + skipped);
            File.WriteAllText(outFile, sb.ToString());
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Render();
            Graphics g = e.Graphics;
            g.Clear(Color.Black);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float s = Math.Min(ClientSize.Width / (float)VW, ClientSize.Height / (float)VH);
            float w = VW * s, h = VH * s;
            float ox = (ClientSize.Width - w) / 2f;
            float oy = (ClientSize.Height - h) / 2f;
            g.DrawImage(frame, ox, oy, w, h);
        }
    }
}
