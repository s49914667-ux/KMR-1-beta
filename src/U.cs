using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace KMR1
{
    // Small drawing / math helpers (C# 5 compatible).
    static class U
    {
        public static readonly Random Rng = new Random(10122026);
        static readonly Dictionary<int, SolidBrush> Brushes = new Dictionary<int, SolidBrush>();
        static readonly Dictionary<long, Pen> Pens = new Dictionary<long, Pen>();

        public static float Clamp(float v, float a, float b) { return v < a ? a : (v > b ? b : v); }
        public static int ClampI(int v, int a, int b) { return v < a ? a : (v > b ? b : v); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
        public static float Dist(float x1, float y1, float x2, float y2)
        { float dx = x2 - x1, dy = y2 - y1; return (float)Math.Sqrt(dx * dx + dy * dy); }
        public static float AngleTo(float x1, float y1, float x2, float y2) { return (float)Math.Atan2(y2 - y1, x2 - x1); }

        public static float WrapPi(float a)
        {
            a = a % (float)(Math.PI * 2);
            if (a > Math.PI) a -= (float)(Math.PI * 2);
            if (a < -Math.PI) a += (float)(Math.PI * 2);
            return a;
        }

        public static float RotToward(float cur, float target, float maxStep)
        {
            float d = WrapPi(target - cur);
            if (d > maxStep) d = maxStep;
            else if (d < -maxStep) d = -maxStep;
            return cur + d;
        }

        public static float EaseOut(float t) { t = Clamp(t, 0, 1); return 1 - (1 - t) * (1 - t); }
        public static float EaseInOut(float t) { t = Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

        public static Color C(int r, int g, int b) { return Color.FromArgb(255, r, g, b); }
        public static Color A(int a, int r, int g, int b) { return Color.FromArgb(U.ClampI(a, 0, 255), r, g, b); }
        public static Color WithA(Color c, int a) { return Color.FromArgb(ClampI(a, 0, 255), c.R, c.G, c.B); }
        public static Color Mix(Color a, Color b, float t)
        {
            t = Clamp(t, 0, 1);
            return Color.FromArgb(255, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }
        public static Color Shade(Color c, float f)
        {
            return Color.FromArgb(c.A, ClampI((int)(c.R * f), 0, 255), ClampI((int)(c.G * f), 0, 255), ClampI((int)(c.B * f), 0, 255));
        }

        public static SolidBrush Br(Color c)
        {
            int k = c.ToArgb();
            SolidBrush b;
            if (!Brushes.TryGetValue(k, out b)) { b = new SolidBrush(c); Brushes[k] = b; }
            return b;
        }

        public static Pen P(Color c, float w)
        {
            long k = ((long)c.ToArgb() << 24) ^ (long)(w * 64f);
            Pen p;
            if (!Pens.TryGetValue(k, out p))
            {
                p = new Pen(c, w);
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;
                Pens[k] = p;
            }
            return p;
        }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = Math.Min(rad * 2f, Math.Min(r.Width, r.Height));
            if (d <= 0.5f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, Brush b, RectangleF r, float rad)
        {
            using (GraphicsPath p = Round(r, rad)) g.FillPath(b, p);
        }
        public static void DrawRound(Graphics g, Pen pen, RectangleF r, float rad)
        {
            using (GraphicsPath p = Round(r, rad)) g.DrawPath(pen, p);
        }

        public static void Shadow(Graphics g, RectangleF r, float rad, float ox, float oy, int alpha)
        {
            FillRound(g, Br(A(alpha, 0, 0, 0)), new RectangleF(r.X + ox, r.Y + oy, r.Width, r.Height), rad);
        }

        public static void Text(Graphics g, string s, Font f, Brush b, RectangleF r, StringAlignment ha, StringAlignment va)
        {
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = ha;
                sf.LineAlignment = va;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                g.DrawString(s, f, b, r, sf);
            }
        }

        public static void TextShadow(Graphics g, string s, Font f, Color col, RectangleF r, StringAlignment ha, StringAlignment va, float oy, int alpha)
        {
            Text(g, s, f, Br(A(alpha, 0, 0, 0)), new RectangleF(r.X, r.Y + oy, r.Width, r.Height), ha, va);
            Text(g, s, f, Br(col), r, ha, va);
        }

        // Quadratic/cubic bezier sampling
        public static PointF Cubic(PointF p0, PointF p1, PointF p2, PointF p3, float t)
        {
            float mt = 1 - t;
            float a = mt * mt * mt, b = 3 * mt * mt * t, c = 3 * mt * t * t, d = t * t * t;
            return new PointF(a * p0.X + b * p1.X + c * p2.X + d * p3.X,
                              a * p0.Y + b * p1.Y + c * p2.Y + d * p3.Y);
        }

        public static PointF Polar(float x, float y, float ang, float len)
        {
            return new PointF(x + (float)Math.Cos(ang) * len, y + (float)Math.Sin(ang) * len);
        }
    }
}
