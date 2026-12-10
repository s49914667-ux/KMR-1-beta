using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace KMR1
{
    class UiButton
    {
        public RectangleF R;
        public string Text;
        public bool Hot;
        public bool Primary;
        public UiButton(RectangleF r, string text, bool primary)
        {
            R = r; Text = text; Primary = primary;
        }
    }

    static class Art
    {
        // ---------------- vehicles ----------------

        public static void DrawCar(Graphics g, Car c)
        {
            float L = c.Len, W = c.Wid;
            g.FillEllipse(U.Br(U.A(52, 0, 0, 0)), c.X - L * 0.55f + 3, c.Y - W * 0.62f + 5, L * 1.1f, W * 1.22f);

            GraphicsState st = g.Save();
            g.TranslateTransform(c.X, c.Y);
            g.RotateTransform(c.Angle * 57.29578f);

            // wheels
            using (SolidBrush wb = new SolidBrush(U.C(32, 34, 38)))
            {
                g.FillRectangle(wb, -L * 0.30f, -W * 0.53f, L * 0.20f, W * 0.13f);
                g.FillRectangle(wb, -L * 0.30f, W * 0.40f, L * 0.20f, W * 0.13f);
                g.FillRectangle(wb, L * 0.16f, -W * 0.53f, L * 0.17f, W * 0.13f);
                g.FillRectangle(wb, L * 0.16f, W * 0.40f, L * 0.17f, W * 0.13f);
            }

            RectangleF body = new RectangleF(-L / 2, -W / 2, L, W);
            U.FillRound(g, U.Br(c.Body), body, 6f);
            // top sheen
            U.FillRound(g, U.Br(U.A(34, 255, 255, 255)), new RectangleF(-L / 2 + 2, -W / 2 + 1.5f, L - 4, W * 0.35f), 5f);
            g.DrawPath(U.P(c.BodyDark, 1.2f), U.Round(body, 6f));

            // glass
            float gl = L * 0.20f;
            RectangleF glass = new RectangleF(-L * 0.10f - gl, -W * 0.38f, gl * 2f + L * 0.20f, W * 0.76f);
            U.FillRound(g, U.Br(U.C(46, 62, 74)), glass, 4f);
            // roof
            RectangleF roof = new RectangleF(glass.X + gl * 0.62f, -W * 0.34f, glass.Width - gl * 1.24f, W * 0.68f);
            U.FillRound(g, U.Br(c.Roof), roof, 3f);
            // windshield glint
            using (SolidBrush gl2 = new SolidBrush(U.A(60, 255, 255, 255)))
                g.FillPolygon(gl2, new PointF[] {
                    new PointF(glass.Right - 2, glass.Top + 1.5f),
                    new PointF(glass.Right - gl * 0.5f, glass.Top + 1.5f),
                    new PointF(glass.Right - gl * 0.9f, glass.Bottom - 1.5f),
                    new PointF(glass.Right - gl * 0.5f, glass.Bottom - 1.5f)
                });

            // lights
            using (SolidBrush hb = new SolidBrush(U.C(255, 240, 198)))
            {
                g.FillRectangle(hb, L / 2 - 3.5f, -W / 2 + 3.5f, 3f, 4f);
                g.FillRectangle(hb, L / 2 - 3.5f, W / 2 - 7.5f, 3f, 4f);
            }
            using (SolidBrush tb = new SolidBrush(U.C(214, 58, 52)))
            {
                g.FillRectangle(tb, -L / 2 + 0.5f, -W / 2 + 3.5f, 3f, 4f);
                g.FillRectangle(tb, -L / 2 + 0.5f, W / 2 - 7.5f, 3f, 4f);
            }

            if (c.Kind == 3)
            {
                U.FillRound(g, U.Br(U.C(255, 226, 120)), new RectangleF(-4, -4.5f, 8, 9), 2f);
                g.DrawRectangle(U.P(U.C(180, 150, 50), 1f), -4, -4.5f, 8, 9);
            }
            if (c.Kind == 2)
            {
                using (Pen p = new Pen(U.A(90, 0, 0, 0), 1f))
                {
                    g.DrawLine(p, -L * 0.32f, -W / 2 + 2, -L * 0.32f, W / 2 - 2);
                }
            }

            g.Restore(st);
        }

        // ---------------- player ----------------

        public static void DrawPlayer(Graphics g, float x, float y, float ang, float phase, bool running)
        {
            g.FillEllipse(U.Br(U.A(64, 0, 0, 0)), x - 13 + 2, y - 8 + 4, 30, 17);

            GraphicsState st = g.Save();
            g.TranslateTransform(x, y);
            g.RotateTransform(ang * 57.29578f);
            g.ScaleTransform(1.16f, 1.16f);

            float step = running ? 7.5f : 4.5f;
            float sw = (float)Math.Sin(phase) * step;

            Color jeans = U.C(52, 66, 94);
            Color jacket = U.C(224, 84, 56);
            Color jacketD = U.C(178, 58, 38);
            Color skin = U.C(240, 196, 160);
            Color hair = U.C(46, 34, 26);

            // legs
            U.FillRound(g, U.Br(jeans), new RectangleF(-6 + sw, -8.5f, 12, 6.5f), 3f);
            U.FillRound(g, U.Br(U.Shade(jeans, 0.85f)), new RectangleF(-6 - sw, 2f, 12, 6.5f), 3f);
            // shoes
            U.FillRound(g, U.Br(U.C(32, 30, 30)), new RectangleF(2 + sw, -8f, 5, 5.5f), 2f);
            U.FillRound(g, U.Br(U.C(32, 30, 30)), new RectangleF(2 - sw, 2.5f, 5, 5.5f), 2f);

            // backpack
            U.FillRound(g, U.Br(U.C(44, 56, 74)), new RectangleF(-12, -7.5f, 8, 15), 3.5f);
            U.FillRound(g, U.Br(U.C(70, 86, 110)), new RectangleF(-11, -5.5f, 3, 11), 1.5f);

            // arms
            float armSw = -sw * 0.8f;
            U.FillRound(g, U.Br(jacketD), new RectangleF(-4 + armSw, -13.5f, 12, 5.2f), 2.6f);
            U.FillRound(g, U.Br(jacketD), new RectangleF(-4 - armSw, 8.3f, 12, 5.2f), 2.6f);
            g.FillEllipse(U.Br(skin), 7 + armSw, -13.2f, 4.6f, 4.6f);
            g.FillEllipse(U.Br(skin), 7 - armSw, 8.6f, 4.6f, 4.6f);

            // torso
            U.FillRound(g, U.Br(jacket), new RectangleF(-9, -10.5f, 18, 21), 8f);
            U.FillRound(g, U.Br(U.A(46, 255, 236, 220)), new RectangleF(-7.5f, -9.5f, 8, 9), 4f);
            using (Pen p = new Pen(U.Shade(jacket, 0.7f), 1f))
                g.DrawLine(p, 0, -8.5f, 0, 8.5f);

            // head
            g.FillEllipse(U.Br(hair), 0.8f - 6.8f, -6.8f, 13.6f, 13.6f);
            g.FillEllipse(U.Br(skin), 3.6f - 5.1f, -5.1f, 10.2f, 10.2f);
            g.FillEllipse(U.Br(U.A(55, 255, 220, 180)), 4.4f - 3.2f, -3.2f, 6.4f, 6.4f);
            using (Pen p = new Pen(U.A(110, 30, 22, 18), 1f))
                g.DrawEllipse(p, 0.8f - 6.8f, -6.8f, 13.6f, 13.6f);

            g.Restore(st);
        }

        // ---------------- traffic light ----------------

        public static void DrawLight(Graphics g, float x, float y, bool green, bool yellow, float scale)
        {
            g.FillEllipse(U.Br(U.A(48, 0, 0, 0)), x - 6 * scale, y - 3 * scale, 14 * scale, 8 * scale);
            g.FillEllipse(U.Br(U.C(48, 50, 54)), x - 3.5f * scale, y - 3.5f * scale, 7 * scale, 7 * scale);
            Color c;
            if (green) c = U.C(96, 226, 120);
            else if (yellow) c = U.C(246, 210, 90);
            else c = U.C(240, 92, 82);
            // glow
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(x - 7 * scale, y - 7 * scale, 14 * scale, 14 * scale);
                using (PathGradientBrush pg = new PathGradientBrush(p))
                {
                    pg.CenterColor = U.WithA(c, 120);
                    pg.SurroundColors = new Color[] { U.WithA(c, 0) };
                    g.FillPath(pg, p);
                }
            }
            g.FillEllipse(U.Br(c), x - 2.6f * scale, y - 2.6f * scale, 5.2f * scale, 5.2f * scale);
            g.FillEllipse(U.Br(U.A(150, 255, 255, 255)), x - 1 * scale, y - 1.8f * scale, 2.4f * scale, 2f * scale);
        }

        // ---------------- logo ----------------

        static string logoFamily;
        static FontStyle logoStyle = FontStyle.Bold;

        static void EnsureLogoFont()
        {
            if (logoFamily != null) return;
            string[] tryNames = { "Segoe UI Black", "Arial Black", "Impact", "Segoe UI" };
            InstalledFontCollection col = new InstalledFontCollection();
            for (int i = 0; i < tryNames.Length; i++)
            {
                bool found = false;
                for (int k = 0; k < col.Families.Length; k++)
                    if (string.Equals(col.Families[k].Name, tryNames[i], StringComparison.OrdinalIgnoreCase)) { found = true; break; }
                if (found) { logoFamily = tryNames[i]; break; }
            }
            if (logoFamily == null) logoFamily = "Segoe UI";
            if (logoFamily == "Segoe UI") logoStyle = FontStyle.Bold;
            else logoStyle = FontStyle.Regular;
        }

        // Draws "КМР 1" logo centred at (cx, cy) with target width maxW. Returns bounds.
        public static RectangleF DrawLogo(Graphics g, float cx, float cy, float maxW, float alphaMultiplier, bool withBadge)
        {
            EnsureLogoFont();
            RectangleF bounds;
            using (FontFamily ff = new FontFamily(logoFamily))
            using (GraphicsPath raw = new GraphicsPath())
            {
                StringFormat sf = StringFormat.GenericTypographic;
                raw.AddString("КМР 1", ff, (int)logoStyle, 160f, new PointF(0, 0), sf);
                RectangleF b = raw.GetBounds();
                if (b.Width < 1) { return new RectangleF(cx - 100, cy - 30, 200, 60); }
                float sc = maxW / b.Width;
                if (withBadge)
                {
                    float estH = maxW * (b.Height / b.Width);
                    cx -= estH * 0.28f;
                }
                using (Matrix m = new Matrix(sc, 0f, 0f, sc,
                    cx - (b.X + b.Width / 2f) * sc, cy - (b.Y + b.Height / 2f) * sc))
                {
                    raw.Transform(m);
                }
                bounds = raw.GetBounds();
                int alpha = (int)(255 * U.Clamp(alphaMultiplier, 0, 1));
                float ow = Math.Max(2.5f, bounds.Height * 0.055f);

                // drop shadow
                using (GraphicsPath sh = (GraphicsPath)raw.Clone())
                using (Matrix sm = new Matrix())
                {
                    sm.Translate(bounds.Width * 0.012f, bounds.Height * 0.07f);
                    sh.Transform(sm);
                    g.FillPath(U.Br(U.A((int)(alpha * 0.45f), 2, 8, 18)), sh);
                }

                // outer outline
                using (Pen op = new Pen(U.A(alpha, 10, 26, 48), ow * 2.1f))
                {
                    op.LineJoin = LineJoin.Round;
                    g.DrawPath(op, raw);
                }
                // brand outline
                using (Pen op2 = new Pen(U.A(alpha, 34, 78, 132), ow * 1.1f))
                {
                    op2.LineJoin = LineJoin.Round;
                    g.DrawPath(op2, raw);
                }
                // gradient fill
                using (LinearGradientBrush lg = new LinearGradientBrush(
                    new RectangleF(bounds.X, bounds.Y - 4, Math.Max(2f, bounds.Width), bounds.Height + 8),
                    U.A(alpha, 255, 255, 255), U.A(alpha, 150, 216, 255), 90f))
                {
                    g.FillPath(lg, raw);
                }
                // top shine strip
                GraphicsState gs = g.Save();
                using (GraphicsPath clip = (GraphicsPath)raw.Clone()) g.SetClip(clip);
                using (LinearGradientBrush hl = new LinearGradientBrush(
                    new RectangleF(bounds.X, bounds.Y, Math.Max(2f, bounds.Width), bounds.Height * 0.55f),
                    U.A((int)(alpha * 0.55f), 255, 255, 255), U.A(0, 255, 255, 255), 90f))
                {
                    g.FillRectangle(hl, bounds.X, bounds.Y, bounds.Width, bounds.Height * 0.5f);
                }
                g.Restore(gs);

                if (withBadge)
                {
                    float bw = bounds.Height * 0.52f;
                    RectangleF br = new RectangleF(bounds.Right + bounds.Height * 0.03f, bounds.Top + bounds.Height * 0.04f, bw, bw * 0.78f);
                    U.FillRound(g, U.Br(U.A(alpha, 0, 0, 0)), new RectangleF(br.X + 4, br.Y + 6, br.Width, br.Height), bw * 0.24f);
                    using (LinearGradientBrush bg = new LinearGradientBrush(br, U.A(alpha, 255, 167, 66), U.A(alpha, 230, 88, 40), 90f))
                    {
                        using (GraphicsPath bp = U.Round(br, bw * 0.24f)) g.FillPath(bg, bp);
                    }
                    using (Pen pp = new Pen(U.A(alpha, 255, 214, 150), 2f))
                    {
                        using (GraphicsPath bp = U.Round(br, bw * 0.24f)) g.DrawPath(pp, bp);
                    }
                    using (Font f = new Font("Segoe UI", bw * 0.52f, FontStyle.Bold, GraphicsUnit.Pixel))
                    {
                        U.Text(g, "2D", f, U.Br(U.A(alpha, 255, 255, 255)),
                            new RectangleF(br.X, br.Y + bw * 0.02f, br.Width, br.Height), StringAlignment.Center, StringAlignment.Center);
                    }
                }
            }
            return bounds;
        }

        // ---------------- buttons ----------------

        public static void DrawButton(Graphics g, UiButton b, float t)
        {
            RectangleF r = b.R;
            float lift = b.Hot ? 1.5f : 0f;
            r = new RectangleF(r.X, r.Y - lift, r.Width, r.Height);

            if (b.Primary)
            {
                U.Shadow(g, r, r.Height * 0.34f, 0, b.Hot ? 12 : 8, 90);
                RectangleF glow = RectangleF.Inflate(r, 8, 8);
                using (GraphicsPath gp = U.Round(glow, r.Height * 0.5f))
                using (PathGradientBrush pg = new PathGradientBrush(gp))
                {
                    pg.CenterColor = U.A(b.Hot ? 110 : 60, 90, 170, 255);
                    pg.SurroundColors = new Color[] { U.A(0, 90, 170, 255) };
                    g.FillPath(pg, gp);
                }
                using (LinearGradientBrush lg = new LinearGradientBrush(r,
                    b.Hot ? U.C(96, 176, 255) : U.C(72, 150, 246),
                    b.Hot ? U.C(44, 118, 228) : U.C(30, 92, 202), 90f))
                {
                    using (GraphicsPath p = U.Round(r, r.Height * 0.34f)) g.FillPath(lg, p);
                }
                using (LinearGradientBrush gl = new LinearGradientBrush(
                    new RectangleF(r.X, r.Y, r.Width, r.Height * 0.5f), U.A(85, 255, 255, 255), U.A(0, 255, 255, 255), 90f))
                {
                    using (GraphicsPath p = U.Round(new RectangleF(r.X + 6, r.Y + 3, r.Width - 12, r.Height * 0.42f), r.Height * 0.2f))
                        g.FillPath(gl, p);
                }
                using (Pen p = new Pen(U.A(190, 190, 230, 255), 2f))
                using (GraphicsPath pp = U.Round(r, r.Height * 0.34f)) g.DrawPath(p, pp);
            }
            else
            {
                U.Shadow(g, r, r.Height * 0.34f, 0, 7, 70);
                using (LinearGradientBrush lg = new LinearGradientBrush(r,
                    U.A(235, b.Hot ? 40 : 26, b.Hot ? 58 : 40, b.Hot ? 84 : 62),
                    U.A(235, b.Hot ? 20 : 12, b.Hot ? 30 : 20, b.Hot ? 48 : 34), 90f))
                {
                    using (GraphicsPath p = U.Round(r, r.Height * 0.34f)) g.FillPath(lg, p);
                }
                using (Pen p = new Pen(U.A(b.Hot ? 160 : 90, 150, 190, 235), 1.6f))
                using (GraphicsPath pp = U.Round(r, r.Height * 0.34f)) g.DrawPath(p, pp);
            }

            using (Font f = new Font("Segoe UI", r.Height * 0.40f, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                U.Text(g, b.Text, f, U.Br(b.Primary ? U.C(255, 255, 255) : U.C(212, 228, 245)),
                    new RectangleF(r.X, r.Y + 1, r.Width, r.Height), StringAlignment.Center, StringAlignment.Center);
            }
        }
    }
}
