using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using KMR1;

namespace KMR1.Setup
{
    // Рисование в стиле игры: логотип, кнопки, чекбоксы.
    static class Art
    {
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

                using (GraphicsPath sh = (GraphicsPath)raw.Clone())
                using (Matrix sm = new Matrix())
                {
                    sm.Translate(bounds.Width * 0.012f, bounds.Height * 0.07f);
                    sh.Transform(sm);
                    g.FillPath(U.Br(U.A((int)(alpha * 0.45f), 2, 8, 18)), sh);
                }

                using (Pen op = new Pen(U.A(alpha, 10, 26, 48), ow * 2.1f))
                {
                    op.LineJoin = LineJoin.Round;
                    g.DrawPath(op, raw);
                }
                using (Pen op2 = new Pen(U.A(alpha, 34, 78, 132), ow * 1.1f))
                {
                    op2.LineJoin = LineJoin.Round;
                    g.DrawPath(op2, raw);
                }
                using (LinearGradientBrush lg = new LinearGradientBrush(
                    new RectangleF(bounds.X, bounds.Y - 4, Math.Max(2f, bounds.Width), bounds.Height + 8),
                    U.A(alpha, 255, 255, 255), U.A(alpha, 150, 216, 255), 90f))
                {
                    g.FillPath(lg, raw);
                }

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

        public static void DrawButton(Graphics g, RectangleF r, string text, bool primary, bool hot, bool enabled)
        {
            float a = enabled ? 1f : 0.45f;
            float lift = (hot && enabled) ? 1.5f : 0f;
            r = new RectangleF(r.X, r.Y - lift, r.Width, r.Height);
            float rad = r.Height * 0.32f;

            if (primary)
            {
                U.Shadow(g, r, rad, 0, hot ? 12 : 8, (int)(90 * a));
                if (enabled)
                {
                    RectangleF glow = RectangleF.Inflate(r, 8, 8);
                    using (GraphicsPath gp = U.Round(glow, rad + 8))
                    using (PathGradientBrush pg = new PathGradientBrush(gp))
                    {
                        pg.CenterColor = U.A(hot ? 110 : 60, 90, 170, 255);
                        pg.SurroundColors = new Color[] { U.A(0, 90, 170, 255) };
                        g.FillPath(pg, gp);
                    }
                }
                using (LinearGradientBrush lg = new LinearGradientBrush(r,
                    hot ? U.A((int)(255 * a), 96, 176, 255) : U.A((int)(255 * a), 72, 150, 246),
                    hot ? U.A((int)(255 * a), 44, 118, 228) : U.A((int)(255 * a), 30, 92, 202), 90f))
                {
                    using (GraphicsPath p = U.Round(r, rad)) g.FillPath(lg, p);
                }
                using (LinearGradientBrush gl = new LinearGradientBrush(
                    new RectangleF(r.X, r.Y, r.Width, r.Height * 0.5f), U.A((int)(85 * a), 255, 255, 255), U.A(0, 255, 255, 255), 90f))
                {
                    using (GraphicsPath p = U.Round(new RectangleF(r.X + 6, r.Y + 3, r.Width - 12, r.Height * 0.42f), r.Height * 0.2f))
                        g.FillPath(gl, p);
                }
                using (Pen p = new Pen(U.A((int)(190 * a), 190, 230, 255), 2f))
                using (GraphicsPath pp = U.Round(r, rad)) g.DrawPath(p, pp);
            }
            else
            {
                U.Shadow(g, r, rad, 0, 7, (int)(70 * a));
                using (LinearGradientBrush lg = new LinearGradientBrush(r,
                    U.A((int)(235 * a), hot ? 40 : 26, hot ? 58 : 40, hot ? 84 : 62),
                    U.A((int)(235 * a), hot ? 20 : 12, hot ? 30 : 20, hot ? 48 : 34), 90f))
                {
                    using (GraphicsPath p = U.Round(r, rad)) g.FillPath(lg, p);
                }
                using (Pen p = new Pen(U.A((int)((hot ? 160 : 90) * a), 150, 190, 235), 1.6f))
                using (GraphicsPath pp = U.Round(r, rad)) g.DrawPath(p, pp);
            }

            using (Font f = new Font("Segoe UI", r.Height * 0.38f, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                U.Text(g, text, f, U.Br(U.A((int)(255 * a), primary ? 255 : 212, primary ? 255 : 228, primary ? 255 : 245)),
                    new RectangleF(r.X, r.Y - 3f, r.Width, r.Height + 6f), StringAlignment.Center, StringAlignment.Center);
            }
        }

        public static void DrawCheck(Graphics g, float x, float y, bool on)
        {
            RectangleF box = new RectangleF(x, y, 20, 20);
            if (on)
            {
                U.Shadow(g, box, 6f, 0, 3, 70);
                using (LinearGradientBrush b = new LinearGradientBrush(box, U.C(94, 200, 255), U.C(48, 118, 236), 90f))
                using (GraphicsPath p = U.Round(box, 6f)) g.FillPath(b, p);
                using (Pen pen = new Pen(U.A(230, 255, 255, 255), 2.6f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawLines(pen, new PointF[] {
                        new PointF(x + 5f, y + 10.5f),
                        new PointF(x + 8.6f, y + 14f),
                        new PointF(x + 15.2f, y + 6.2f) });
                }
                using (Pen bp = new Pen(U.A(180, 170, 220, 255), 1.2f))
                using (GraphicsPath p = U.Round(box, 6f)) g.DrawPath(bp, p);
            }
            else
            {
                using (GraphicsPath p = U.Round(box, 6f)) g.FillPath(U.Br(U.A(200, 16, 24, 38)), p);
                using (Pen bp = new Pen(U.A(150, 96, 130, 176), 1.4f))
                using (GraphicsPath p = U.Round(box, 6f)) g.DrawPath(bp, p);
            }
        }
    }
}
