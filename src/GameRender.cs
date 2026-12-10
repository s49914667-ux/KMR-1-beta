using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace KMR1
{
    partial class GameForm
    {
        void Render()
        {
            using (Graphics g = Graphics.FromImage(frame))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                g.Clear(Color.FromArgb(6, 9, 14));

                if (state == St.Splash) RenderSplash(g);
                else if (state == St.Menu) RenderMenu(g);
                else RenderGame(g, state == St.Pause);
            }
        }

        // ---------------- splash ----------------

        void RenderSplash(Graphics g)
        {
            using (LinearGradientBrush lg = new LinearGradientBrush(new Rectangle(0, 0, VW, VH),
                U.C(6, 9, 17), U.C(13, 25, 43), 90f))
                g.FillRectangle(lg, 0, 0, VW, VH);

            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(VW / 2f - 460, 300 - 300, 920, 680);
                using (PathGradientBrush pg = new PathGradientBrush(p))
                {
                    pg.CenterColor = U.A(46, 64, 140, 240);
                    pg.SurroundColors = new Color[] { U.A(0, 20, 50, 110) };
                    g.FillPath(pg, p);
                }
            }

            // faint city silhouette bottom
            Random rr = new Random(4);
            using (SolidBrush sb = new SolidBrush(U.A(30, 90, 150, 220)))
            {
                float x = -20;
                while (x < VW + 20)
                {
                    float w = 40 + (float)rr.NextDouble() * 70;
                    float h = 30 + (float)rr.NextDouble() * 90;
                    g.FillRectangle(sb, x, VH - h - 60, w, h);
                    x += w + 14;
                }
            }

            float t = splashT;
            float e = U.EaseOut(t / 1.15f);
            float alpha = U.Clamp(t / 0.55f, 0f, 1f);
            float sc = 0.86f + 0.14f * e;

            Art.DrawLogo(g, VW / 2f, 296, 520f * sc, alpha, true);

            U.Text(g, "ВЕРСИЯ  v-10122026", fCaption, U.Br(U.A((int)(170 * alpha), 132, 176, 222)),
                new RectangleF(0, 412, VW, 30), StringAlignment.Center, StringAlignment.Center);

            float prog = U.Clamp(t / 3.0f, 0f, 1f);
            RectangleF bar = new RectangleF(VW / 2f - 170, 500, 340, 6);
            U.FillRound(g, U.Br(U.A(160, 20, 34, 54)), bar, 3f);
            if (prog > 0.01f)
            {
                using (LinearGradientBrush lg = new LinearGradientBrush(
                    new RectangleF(bar.X, bar.Y, Math.Max(8f, bar.Width * prog), bar.Height),
                    U.C(94, 200, 255), U.C(58, 128, 246), 0f))
                {
                    U.FillRound(g, lg, new RectangleF(bar.X, bar.Y, Math.Max(8f, bar.Width * prog), bar.Height), 3f);
                }
            }

            string dots = "";
            int nd = (int)(t * 2.5f) % 4;
            for (int i = 0; i < nd; i++) dots += "·";
            U.Text(g, "Загрузка города" + dots, fVersion, U.Br(U.A(150, 150, 176, 206)),
                new RectangleF(0, 516, VW, 26), StringAlignment.Center, StringAlignment.Center);

            U.Text(g, "© 2026  КМР 1 · 2D", fVersion, U.Br(U.A(90, 160, 176, 200)),
                new RectangleF(0, VH - 46, VW, 24), StringAlignment.Center, StringAlignment.Center);
        }

        // ---------------- menu ----------------

        void RenderMenu(Graphics g)
        {
            DrawWorld(g);

            using (LinearGradientBrush lg = new LinearGradientBrush(new Rectangle(0, 0, VW, VH),
                U.A(140, 6, 12, 26), U.A(214, 3, 6, 15), 90f))
                g.FillRectangle(lg, 0, 0, VW, VH);
            g.DrawImage(vignette, 0, 0, VW, VH);

            // glow behind logo
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(VW / 2f - 380, 60, 760, 420);
                using (PathGradientBrush pg = new PathGradientBrush(p))
                {
                    pg.CenterColor = U.A(38, 60, 150, 255);
                    pg.SurroundColors = new Color[] { U.A(0, 60, 150, 255) };
                    g.FillPath(pg, p);
                }
            }

            float bob = (float)Math.Sin(time * 1.3f) * 4f;
            Art.DrawLogo(g, VW / 2f, 196 + bob, 640f, 1f, true);

            U.TextShadow(g, "ВЕРСИЯ  v-10122026", fCaption, U.C(150, 190, 232),
                new RectangleF(0, 318 + bob, VW, 26), StringAlignment.Center, StringAlignment.Center, 2f, 160);

            // thin divider
            using (Pen p = new Pen(U.A(70, 120, 165, 220), 1.5f))
            {
                g.DrawLine(p, VW / 2f - 165, 352, VW / 2f - 60, 352);
                g.DrawLine(p, VW / 2f + 60, 352, VW / 2f + 165, 352);
            }
            g.FillEllipse(U.Br(U.A(160, 226, 168, 72)), VW / 2f - 3, 349, 6, 6);

            Art.DrawButton(g, btnPlay, time);
            Art.DrawButton(g, btnQuit, time);

            U.Text(g, "WASD — движение      SHIFT — бег", fHudSmall,
                U.Br(U.A(180, 186, 208, 232)), new RectangleF(0, 590, VW, 24),
                StringAlignment.Center, StringAlignment.Center);

            U.Text(g, "© 2026 КМР 1 (2D) · город, трафик, свобода", fVersion,
                U.Br(U.A(90, 170, 188, 213)), new RectangleF(0, VH - 42, VW, 24),
                StringAlignment.Center, StringAlignment.Center);
        }

        // ---------------- game ----------------

        void RenderGame(Graphics g, bool paused)
        {
            DrawWorld(g);
            DrawHud(g);
            if (fadeIn > 0.001f)
            {
                g.FillRectangle(U.Br(U.A((int)(U.Clamp(fadeIn, 0f, 1f) * 235f), 3, 6, 12)), 0, 0, VW, VH);
            }
            if (paused) DrawPause(g);
        }

        void DrawWorld(Graphics g)
        {
            int left = U.ClampI((int)Math.Round(camX - VW / 2f), 0, (int)World.Size - VW);
            int top = U.ClampI((int)Math.Round(camY - VH / 2f), 0, (int)World.Size - VH);

            g.DrawImage(world.Ground, new Rectangle(0, 0, VW, VH),
                new Rectangle(left, top, VW, VH), GraphicsUnit.Pixel);

            GraphicsState st = g.Save();
            g.TranslateTransform(-left, -top);

            // traffic lights
            int i0 = Math.Max(0, (int)((left - 80 - World.Margin) / World.CellSz));
            int i1 = Math.Min(World.N - 1, (int)((left + VW + 80 - World.Margin) / World.CellSz) + 1);
            int j0 = Math.Max(0, (int)((top - 80 - World.Margin) / World.CellSz));
            int j1 = Math.Min(World.N - 1, (int)((top + VH + 80 - World.Margin) / World.CellSz) + 1);
            float o = World.RoadHalf + 10f;
            for (int i = i0; i <= i1; i++)
            {
                for (int j = j0; j <= j1; j++)
                {
                    PointF c = World.Node(i, j);
                    bool nsG, nsY, ewG, ewY;
                    world.LightState(i, j, out nsG, out nsY, out ewG, out ewY);
                    Art.DrawLight(g, c.X + o, c.Y - o, nsG, nsY, 1f);
                    Art.DrawLight(g, c.X - o, c.Y + o, nsG, nsY, 1f);
                    Art.DrawLight(g, c.X - o, c.Y - o, ewG, ewY, 1f);
                    Art.DrawLight(g, c.X + o, c.Y + o, ewG, ewY, 1f);
                }
            }

            // dust
            for (int i = 0; i < dust.Count; i++)
            {
                Dust d = dust[i];
                int a = (int)(70 * (d.Life / d.Max));
                g.FillEllipse(U.Br(U.A(a, d.Col.R, d.Col.G, d.Col.B)),
                    d.X - d.Size / 2f, d.Y - d.Size / 2f, d.Size, d.Size);
            }

            // cars
            for (int i = 0; i < world.Cars.Count; i++)
            {
                Car c = world.Cars[i];
                if (c.X < left - 100 || c.X > left + VW + 100 || c.Y < top - 100 || c.Y > top + VH + 100) continue;
                Art.DrawCar(g, c);
            }

            if (state == St.Play || state == St.Pause)
                Art.DrawPlayer(g, px, py, pAng, pPhase, pRun);

            g.Restore(st);

            g.DrawImage(vignette, 0, 0, VW, VH);
        }

        void DrawHud(Graphics g)
        {
            // top-left brand
            {
                U.TextShadow(g, "КМР 1", fBrand, U.C(242, 247, 255),
                    new RectangleF(28, 18, 200, 32), StringAlignment.Near, StringAlignment.Center, 2f, 150);
                float w = g.MeasureString("КМР 1", fBrand).Width;
                RectangleF pill = new RectangleF(28 + w + 8, 22, 32, 20);
                using (LinearGradientBrush lg = new LinearGradientBrush(pill, U.C(255, 168, 66), U.C(228, 88, 40), 90f))
                    U.FillRound(g, lg, pill, 6f);
                U.Text(g, "2D", fMini, U.Br(U.C(255, 255, 255)), pill, StringAlignment.Center, StringAlignment.Center);
            }

            // minimap
            RectangleF map = new RectangleF(VW - 30 - 206, 24, 206, 206);
            U.Shadow(g, map, 12f, 0, 6, 80);
            U.FillRound(g, U.Br(U.A(212, 10, 16, 26)), map, 12f);
            RectangleF inner = RectangleF.Inflate(map, -7, -7);
            GraphicsState st = g.Save();
            using (GraphicsPath clip = U.Round(inner, 8f)) g.SetClip(clip);
            g.DrawImage(world.Mini, inner.X, inner.Y, inner.Width, inner.Height);
            float ws = inner.Width / World.Size;
            for (int i = 0; i < world.Cars.Count; i++)
            {
                Car c = world.Cars[i];
                g.FillEllipse(U.Br(U.A(170, 235, 240, 248)),
                    inner.X + c.X * ws - 1.4f, inner.Y + c.Y * ws - 1.4f, 2.8f, 2.8f);
            }
            // viewport
            RectangleF vp = new RectangleF(inner.X + (camX - VW / 2f) * ws, inner.Y + (camY - VH / 2f) * ws, VW * ws, VH * ws);
            using (Pen p = new Pen(U.A(90, 255, 255, 255), 1f)) g.DrawRectangle(p, vp.X, vp.Y, vp.Width, vp.Height);
            // player
            g.FillEllipse(U.Br(U.A(110, 120, 255, 150)), inner.X + px * ws - 6, inner.Y + py * ws - 6, 12, 12);
            g.FillEllipse(U.Br(U.C(130, 255, 160)), inner.X + px * ws - 3, inner.Y + py * ws - 3, 6, 6);
            g.Restore(st);
            using (Pen p = new Pen(U.A(120, 150, 190, 235), 1.5f)) U.DrawRound(g, p, map, 12f);
            U.Text(g, "КАРТА", fMini, U.Br(U.A(130, 170, 196, 224)),
                new RectangleF(map.X, map.Bottom + 5, map.Width, 16), StringAlignment.Center, StringAlignment.Center);

            // controls panel
            RectangleF cp = new RectangleF(26, VH - 26 - 104, 318, 104);
            U.Shadow(g, cp, 10f, 0, 5, 70);
            using (LinearGradientBrush lg = new LinearGradientBrush(cp, U.A(238, 12, 19, 30), U.A(246, 7, 11, 20), 90f))
                U.FillRound(g, lg, cp, 10f);
            using (Pen p = new Pen(U.A(70, 120, 160, 210), 1.2f)) U.DrawRound(g, p, cp, 10f);

            string[,] rows = { { "WASD", "движение" }, { "SHIFT", "бег" }, { "ESC", "пауза" } };
            float yy = cp.Y + 13;
            for (int r = 0; r < 3; r++)
            {
                RectangleF chip = new RectangleF(cp.X + 14, yy, 56, 22);
                U.FillRound(g, U.Br(U.A(230, 22, 34, 50)), chip, 5f);
                using (Pen p = new Pen(U.A(140, 74, 122, 178), 1f)) U.DrawRound(g, p, chip, 5f);
                U.Text(g, rows[r, 0], fMini, U.Br(U.C(158, 202, 246)), chip, StringAlignment.Center, StringAlignment.Center);
                U.Text(g, rows[r, 1], fHudSmall, U.Br(U.A(205, 198, 216, 236)),
                    new RectangleF(cp.X + 82, yy, 220, 22), StringAlignment.Near, StringAlignment.Center);
                yy += 27;
            }

            // version
            string ver = "v-10122026   ·   " + (fps > 1f ? ((int)Math.Round(fps)).ToString() : "60") + " FPS";
            U.TextShadow(g, ver, fVersion, U.C(168, 188, 214),
                new RectangleF(VW - 330, VH - 40, 300, 22), StringAlignment.Far, StringAlignment.Center, 2f, 130);
        }

        void DrawPause(Graphics g)
        {
            using (SolidBrush b = new SolidBrush(U.A(168, 4, 8, 16))) g.FillRectangle(b, 0, 0, VW, VH);
            g.DrawImage(vignette, 0, 0, VW, VH);

            RectangleF pr = new RectangleF(420, 176, 440, 428);
            U.Shadow(g, pr, 18f, 0, 14, 110);
            using (LinearGradientBrush lg = new LinearGradientBrush(pr, U.A(238, 16, 26, 42), U.A(244, 8, 13, 22), 90f))
                U.FillRound(g, lg, pr, 18f);
            using (Pen p = new Pen(U.A(120, 132, 176, 226), 1.6f)) U.DrawRound(g, p, pr, 18f);

            using (Font f = new Font("Segoe UI", 52f, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                U.TextShadow(g, "ПАУЗА", f, U.C(238, 245, 255),
                    new RectangleF(pr.X, pr.Y + 26, pr.Width, 68), StringAlignment.Center, StringAlignment.Center, 3f, 170);
            }
            U.Text(g, "игра приостановлена", fHudSmall, U.Br(U.A(160, 176, 200, 228)),
                new RectangleF(pr.X, pr.Y + 88, pr.Width, 22), StringAlignment.Center, StringAlignment.Center);

            Art.DrawButton(g, btnResume, time);
            Art.DrawButton(g, btnMenu, time);
            Art.DrawButton(g, btnQuit2, time);

            U.Text(g, "ESC — продолжить", fVersion, U.Br(U.A(130, 160, 188, 216)),
                new RectangleF(pr.X, pr.Bottom - 44, pr.Width, 22), StringAlignment.Center, StringAlignment.Center);
        }
    }
}
