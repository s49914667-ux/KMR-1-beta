using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace KMR1
{
    partial class World
    {
        static readonly Color ColGrass = U.C(106, 140, 92);
        static readonly Color ColGrassDark = U.C(88, 120, 76);
        static readonly Color ColGrassLight = U.C(124, 158, 106);
        static readonly Color ColAsphalt = U.C(64, 68, 74);
        static readonly Color ColWalk = U.C(198, 201, 204);
        static readonly Color ColWalkDark = U.C(171, 175, 179);
        static readonly Color ColCourt = U.C(180, 179, 171);

        void BuildStatic()
        {
            Ground = new Bitmap((int)Size, (int)Size, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(Ground))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TextRenderingHint = TextRenderingHint.AntiAlias;

                DrawGrass(g);
                DrawRoads(g);
                DrawMarkings(g);
                DrawBlocks(g);
                DrawBorderGreens(g);
            }
            MakeMini();
        }

        void DrawGrass(Graphics g)
        {
            g.FillRectangle(U.Br(ColGrass), 0, 0, Size, Size);
            Random rr = new Random(11);
            for (int i = 0; i < 900; i++)
            {
                float x = (float)rr.NextDouble() * Size;
                float y = (float)rr.NextDouble() * Size;
                float w = 30f + (float)rr.NextDouble() * 150f;
                float h = 20f + (float)rr.NextDouble() * 90f;
                Color c = rr.Next(2) == 0 ? U.A(26, 70, 100, 58) : U.A(24, 150, 178, 120);
                g.FillEllipse(U.Br(c), x, y, w, h);
            }
            for (int i = 0; i < 5200; i++)
            {
                float x = (float)rr.NextDouble() * Size;
                float y = (float)rr.NextDouble() * Size;
                Color c = rr.Next(2) == 0 ? U.A(70, 78, 110, 66) : U.A(60, 150, 176, 116);
                g.FillRectangle(U.Br(c), x, y, 2.2f, 1.6f);
            }
        }

        void DrawRoads(Graphics g)
        {
            using (SolidBrush b = new SolidBrush(ColAsphalt))
            {
                for (int i = 0; i < N; i++)
                {
                    float x = Margin + i * CellSz;
                    float y = Margin + i * CellSz;
                    g.FillRectangle(b, x - RoadHalf, 0, RoadHalf * 2f, Size);
                    g.FillRectangle(b, 0, y - RoadHalf, Size, RoadHalf * 2f);
                }
            }

            // asphalt noise
            Random rr = new Random(5);
            int made = 0;
            while (made < 14000)
            {
                float x = (float)rr.NextDouble() * Size;
                float y = (float)rr.NextDouble() * Size;
                if (!OnRoad(x, y)) continue;
                made++;
                Color c = rr.Next(2) == 0 ? U.A(30, 30, 34, 30) : U.A(26, 190, 194, 198);
                g.FillRectangle(U.Br(c), x, y, 2f, 2f);
            }

            // soft edges on asphalt (curbs shade)
            using (SolidBrush sh = new SolidBrush(U.A(50, 0, 0, 0)))
            {
                for (int i = 0; i < N; i++)
                {
                    float x = Margin + i * CellSz;
                    float y = Margin + i * CellSz;
                    g.FillRectangle(sh, x - RoadHalf, 0, 3, Size);
                    g.FillRectangle(sh, x + RoadHalf - 3, 0, 3, Size);
                    g.FillRectangle(sh, 0, y - RoadHalf, Size, 3);
                    g.FillRectangle(sh, 0, y + RoadHalf - 3, Size, 3);
                }
            }
        }

        public static bool OnRoad(float x, float y)
        {
            float cell = CellSz;
            int ci = (int)Math.Round((x - Margin) / cell);
            int cj = (int)Math.Round((y - Margin) / cell);
            if (ci >= 0 && ci < N && Math.Abs(x - (Margin + ci * cell)) < RoadHalf) return true;
            if (cj >= 0 && cj < N && Math.Abs(y - (Margin + cj * cell)) < RoadHalf) return true;
            return false;
        }

        void DashLine(Graphics g, float x1, float y1, float x2, float y2, float width, Color col, float dash, float gap)
        {
            float dx = x2 - x1, dy = y2 - y1;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 1) return;
            dx /= len; dy /= len;
            Pen p = U.P(col, width);
            float t = 0;
            while (t < len)
            {
                float e = Math.Min(t + dash, len);
                g.DrawLine(p, x1 + dx * t, y1 + dy * t, x1 + dx * e, y1 + dy * e);
                t += dash + gap;
            }
        }

        void DrawMarkings(Graphics g)
        {
            Color white = U.A(225, 235, 235, 236);
            Color yellow = U.A(215, 226, 186, 96);

            for (int i = 0; i < N; i++)
            {
                for (int j = 0; j < N - 1; j++)
                {
                    float x = Margin + i * CellSz;
                    float y0 = Margin + j * CellSz;
                    float y1 = Margin + (j + 1) * CellSz;
                    DashLine(g, x, y0 + 80, x, y1 - 80, 3f, yellow, 20f, 16f);

                    float yy = Margin + i * CellSz;
                    float x0 = Margin + j * CellSz;
                    float x1 = Margin + (j + 1) * CellSz;
                    DashLine(g, x0 + 80, yy, x1 - 80, yy, 3f, yellow, 20f, 16f);
                }
            }

            for (int i = 0; i < N; i++)
            {
                for (int j = 0; j < N; j++)
                {
                    float cx = Margin + i * CellSz;
                    float cy = Margin + j * CellSz;

                    // crosswalks on four arms
                    CrossWalk(g, cx - RoadHalf, cy - RoadHalf - 21f, RoadHalf * 2f, 15f, false);
                    CrossWalk(g, cx - RoadHalf, cy + RoadHalf + 6f, RoadHalf * 2f, 15f, false);
                    CrossWalk(g, cx - RoadHalf - 21f, cy - RoadHalf, 15f, RoadHalf * 2f, true);
                    CrossWalk(g, cx + RoadHalf + 6f, cy - RoadHalf, 15f, RoadHalf * 2f, true);

                    // stop lines
                    using (SolidBrush wb = new SolidBrush(white))
                    {
                        g.FillRectangle(wb, cx - RoadHalf - 6f, cy + 3f, 4f, RoadHalf - 8f);   // west arm, eastbound
                        g.FillRectangle(wb, cx + RoadHalf + 2f, cy - RoadHalf + 5f, 4f, RoadHalf - 8f); // east arm, westbound
                        g.FillRectangle(wb, cx + 3f, cy + RoadHalf + 2f, RoadHalf - 8f, 4f);   // south arm? (northbound lane)
                        g.FillRectangle(wb, cx - RoadHalf + 5f, cy - RoadHalf - 6f, RoadHalf - 8f, 4f);
                    }

                    // straight arrows on approach lanes
                    if ((i * 7 + j * 3) % 3 != 0)
                    {
                        DrawArrow(g, cx - 92, cy + LaneOff, 0);
                        DrawArrow(g, cx + 92, cy - LaneOff, 2);
                        DrawArrow(g, cx + LaneOff, cy + 92, 3);
                        DrawArrow(g, cx - LaneOff, cy - 92, 1);
                    }
                }
            }
        }

        void CrossWalk(Graphics g, float x, float y, float w, float h, bool verticalBars)
        {
            using (SolidBrush b = new SolidBrush(U.A(180, 232, 233, 234)))
            {
                if (!verticalBars)
                {
                    for (float px = x + 2; px < x + w - 4; px += 14)
                        g.FillRectangle(b, px, y, 7, h);
                }
                else
                {
                    for (float py = y + 2; py < y + h - 4; py += 14)
                        g.FillRectangle(b, x, py, w, 7);
                }
            }
        }

        void DrawArrow(Graphics g, float x, float y, int dir)
        {
            GraphicsState st = g.Save();
            g.TranslateTransform(x, y);
            g.RotateTransform(DirAngle(dir) * 57.29578f);
            using (SolidBrush b = new SolidBrush(U.A(150, 234, 235, 236)))
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddPolygon(new PointF[] {
                    new PointF(-13, -4), new PointF(3, -4), new PointF(3, -10),
                    new PointF(15, 0), new PointF(3, 10), new PointF(3, 4), new PointF(-13, 4)
                });
                g.FillPath(b, p);
            }
            g.Restore(st);
        }

        RectangleF Pad(int i, int j)
        {
            PointF a = Node(i, j), b = Node(i + 1, j + 1);
            return RectangleF.FromLTRB(a.X + RoadHalf, a.Y + RoadHalf, b.X - RoadHalf, b.Y - RoadHalf);
        }

        void DrawBlocks(Graphics g)
        {
            for (int i = 0; i < N - 1; i++)
            {
                for (int j = 0; j < N - 1; j++)
                {
                    RectangleF pad = Pad(i, j);
                    bool park = ((i * 13 + j * 29) % 11) == 4;

                    // sidewalk pad
                    g.FillRectangle(U.Br(ColWalk), pad);
                    using (Pen seam = new Pen(U.A(34, 120, 124, 128), 1f))
                    {
                        for (float sx = pad.Left + 36; sx < pad.Right; sx += 36)
                            g.DrawLine(seam, sx, pad.Top, sx, pad.Bottom);
                        for (float sy = pad.Top + 36; sy < pad.Bottom; sy += 36)
                            g.DrawLine(seam, pad.Left, sy, pad.Right, sy);
                    }
                    g.DrawRectangle(U.P(ColWalkDark, 1.5f), pad.X, pad.Y, pad.Width, pad.Height);

                    RectangleF inner = RectangleF.Inflate(pad, -Sidewalk, -Sidewalk);
                    if (park)
                    {
                        DrawPark(g, inner, i, j);
                        continue;
                    }

                    g.FillRectangle(U.Br(ColCourt), inner);
                    Random rr = new Random(i * 977 + j * 131 + 5);
                    MakeBuildings(g, inner, rr, i, j);
                    AddSideTrees(g, pad, rr, i, j);
                }
            }
        }

        void AddSideTrees(Graphics g, RectangleF pad, Random rr, int i, int j)
        {
            RectangleF inner = RectangleF.Inflate(pad, -Sidewalk + 2, -Sidewalk + 2);
            for (int k = 0; k < 4; k++)
            {
                float t = 0.18f + k * 0.21f;
                if ((i + j + k) % 2 == 0) DrawTree(g, pad.Left + pad.Width * t, pad.Top + 10f, 12f + rr.Next(4), rr);
                if ((i + j + k) % 3 != 0) DrawTree(g, pad.Left + 10f, pad.Top + pad.Height * t, 11f + rr.Next(4), rr);
                if ((i + j + k) % 2 != 0) DrawTree(g, pad.Right - 10f, pad.Top + pad.Height * (1 - t), 11f + rr.Next(4), rr);
            }
            // small lamps at two corners
            Lamp(g, pad.Left + 5, pad.Bottom - 5);
            Lamp(g, pad.Right - 5, pad.Top + 5);
        }

        void Lamp(Graphics g, float x, float y)
        {
            g.FillEllipse(U.Br(U.A(45, 0, 0, 0)), x - 7, y - 4, 16, 8);
            g.FillEllipse(U.Br(U.C(58, 60, 64)), x - 3.5f, y - 3.5f, 7, 7);
            g.FillEllipse(U.Br(U.C(255, 238, 182)), x - 2, y - 2, 4, 4);
        }

        void DrawPark(Graphics g, RectangleF inner, int i, int j)
        {
            Random rr = new Random(i * 313 + j * 71 + 9);
            g.FillRectangle(U.Br(U.C(112, 146, 96)), inner);
            g.FillEllipse(U.Br(U.A(40, 90, 122, 78)), inner.X, inner.Y, inner.Width, inner.Height);
            // paths
            using (SolidBrush p = new SolidBrush(U.C(196, 190, 172)))
            {
                g.FillRectangle(p, inner.Left, inner.Top + inner.Height * 0.44f, inner.Width, 26);
                g.FillRectangle(p, inner.Left + inner.Width * 0.46f, inner.Top, 26, inner.Height);
            }
            for (int k = 0; k < 12; k++)
            {
                float x = inner.Left + 16 + (float)rr.NextDouble() * (inner.Width - 32);
                float y = inner.Top + 16 + (float)rr.NextDouble() * (inner.Height - 32);
                if (Math.Abs(x - (inner.Left + inner.Width * 0.5f)) < 34) continue;
                if (Math.Abs(y - (inner.Top + inner.Height * 0.5f)) < 26) continue;
                DrawTree(g, x, y, 13f + (float)rr.NextDouble() * 7f, rr);
            }
            // benches
            using (SolidBrush b = new SolidBrush(U.C(120, 88, 60)))
            {
                g.FillRectangle(b, inner.Left + 40, inner.Top + inner.Height * 0.44f - 14, 26, 6);
                g.FillRectangle(b, inner.Right - 66, inner.Top + inner.Height * 0.44f + 34, 26, 6);
            }
        }

        static readonly Color[] Facades = {
            U.C(203, 187, 163), U.C(182, 195, 203), U.C(201, 172, 163), U.C(174, 186, 164),
            U.C(212, 201, 180), U.C(166, 172, 185), U.C(193, 179, 158), U.C(171, 185, 191),
            U.C(199, 186, 192), U.C(188, 196, 178)
        };

        void MakeBuildings(Graphics g, RectangleF inner, Random rr, int bi, int bj)
        {
            int layout = rr.Next(10);
            float gap = 9f;
            if (layout < 4)
            {
                RectangleF r = inner;
                float ins = 8 + (float)rr.NextDouble() * 16f;
                r = RectangleF.Inflate(r, -ins, -ins);
                DrawBuilding(g, r, rr);
            }
            else if (layout < 7)
            {
                float split = 0.4f + (float)rr.NextDouble() * 0.2f;
                float sx = inner.Left + inner.Width * split;
                RectangleF a = RectangleF.FromLTRB(inner.Left, inner.Top, sx - gap / 2, inner.Bottom);
                RectangleF b = RectangleF.FromLTRB(sx + gap / 2, inner.Top, inner.Right, inner.Bottom);
                DrawBuilding(g, RectangleF.Inflate(a, -5, -6), rr);
                DrawBuilding(g, RectangleF.Inflate(b, -5, -6), rr);
            }
            else if (layout < 9)
            {
                float split = 0.4f + (float)rr.NextDouble() * 0.2f;
                float sy = inner.Top + inner.Height * split;
                RectangleF a = RectangleF.FromLTRB(inner.Left, inner.Top, inner.Right, sy - gap / 2);
                RectangleF b = RectangleF.FromLTRB(inner.Left, sy + gap / 2, inner.Right, inner.Bottom);
                DrawBuilding(g, RectangleF.Inflate(a, -6, -5), rr);
                DrawBuilding(g, RectangleF.Inflate(b, -6, -5), rr);
            }
            else
            {
                float mx = inner.Left + inner.Width * (0.44f + (float)rr.NextDouble() * 0.12f);
                float my = inner.Top + inner.Height * (0.44f + (float)rr.NextDouble() * 0.12f);
                DrawBuilding(g, RectangleF.FromLTRB(inner.Left, inner.Top, mx - gap / 2, my - gap / 2), rr);
                DrawBuilding(g, RectangleF.FromLTRB(mx + gap / 2, inner.Top, inner.Right, my - gap / 2), rr);
                DrawBuilding(g, RectangleF.FromLTRB(inner.Left, my + gap / 2, mx - gap / 2, inner.Bottom), rr);
                DrawBuilding(g, RectangleF.FromLTRB(mx + gap / 2, my + gap / 2, inner.Right, inner.Bottom), rr);
            }
            if (rr.Next(3) == 0)
            {
                float x = inner.Left + 16 + (float)rr.NextDouble() * (inner.Width - 40);
                float y = inner.Top + 14 + (float)rr.NextDouble() * (inner.Height - 40);
                DrawTree(g, x, y, 12f + (float)rr.NextDouble() * 5f, rr);
            }
        }

        void DrawBuilding(Graphics g, RectangleF r, Random rr)
        {
            if (r.Width < 26 || r.Height < 26) return;
            Solids.Add(r);
            Color baseCol = Facades[rr.Next(Facades.Length)];
            Color roofCol = U.Mix(baseCol, Color.White, 0.24f);
            Color wallCol = U.Shade(baseCol, 0.9f);
            float inset = 6f;

            U.Shadow(g, r, 3f, 9f, 11f, 42);
            U.FillRound(g, U.Br(wallCol), r, 3.5f);
            RectangleF roof = RectangleF.Inflate(r, -inset, -inset);
            U.FillRound(g, U.Br(roofCol), roof, 2.5f);
            using (Pen p = new Pen(U.Mix(roofCol, Color.White, 0.35f), 1.5f))
                U.DrawRound(g, p, RectangleF.Inflate(roof, -1f, -1f), 2f);
            g.DrawRectangle(U.P(U.Shade(baseCol, 0.72f), 1f), r.X, r.Y, r.Width, r.Height);

            GraphicsState st = g.Save();
            using (GraphicsPath clip = U.Round(roof, 2f)) g.SetClip(clip);
            Random dr = new Random((int)(r.X * 7 + r.Y * 13) ^ 0x5A5A);
            int boxes = 1 + dr.Next(4);
            for (int k = 0; k < boxes; k++)
            {
                float bw = 10 + (float)dr.NextDouble() * 18f;
                float bh = 8 + (float)dr.NextDouble() * 14f;
                float bx = roof.Left + 5 + (float)dr.NextDouble() * Math.Max(1f, roof.Width - bw - 10);
                float by = roof.Top + 5 + (float)dr.NextDouble() * Math.Max(1f, roof.Height - bh - 10);
                Color ac = U.C(196, 198, 200);
                g.FillRectangle(U.Br(U.A(50, 0, 0, 0)), bx + 2, by + 2, bw, bh);
                g.FillRectangle(U.Br(ac), bx, by, bw, bh);
                g.FillRectangle(U.Br(U.C(160, 163, 166)), bx, by + bh * 0.55f, bw, Math.Max(1f, bh * 0.2f));
                using (Pen p = new Pen(U.C(150, 153, 156), 1f))
                    for (float lx = bx + 2; lx < bx + bw - 1; lx += 3)
                        g.DrawLine(p, lx, by + 1, lx, by + bh * 0.5f);
            }
            if (dr.Next(3) == 0)
            {
                float cx = roof.Left + roof.Width * (0.25f + (float)dr.NextDouble() * 0.5f);
                float cy = roof.Top + roof.Height * (0.25f + (float)dr.NextDouble() * 0.5f);
                float cr = 7f + (float)dr.NextDouble() * 3f;
                g.FillEllipse(U.Br(U.A(50, 0, 0, 0)), cx - cr + 2, cy - cr + 3, cr * 2, cr * 2);
                g.FillEllipse(U.Br(U.C(178, 180, 182)), cx - cr, cy - cr, cr * 2, cr * 2);
                g.FillEllipse(U.Br(U.C(150, 152, 154)), cx - cr * 0.7f, cy - cr * 0.7f, cr * 1.4f, cr * 1.4f);
                g.FillEllipse(U.Br(U.C(196, 198, 200)), cx - cr * 0.4f, cy - cr * 0.4f, cr * 0.8f, cr * 0.8f);
            }
            if (dr.Next(4) == 0)
            {
                float sx = roof.Left + roof.Width * (0.2f + (float)dr.NextDouble() * 0.6f);
                float sy = roof.Top + roof.Height * (0.2f + (float)dr.NextDouble() * 0.6f);
                g.FillRectangle(U.Br(U.A(180, 150, 190, 205)), sx, sy, 16, 10);
                g.DrawRectangle(U.P(U.C(120, 132, 142), 1f), sx, sy, 16, 10);
            }
            if (dr.Next(3) == 0)
            {
                float ax = roof.Left + roof.Width * (0.15f + (float)dr.NextDouble() * 0.7f);
                float ay = roof.Top + roof.Height * (0.15f + (float)dr.NextDouble() * 0.7f);
                g.FillEllipse(U.Br(U.C(90, 92, 96)), ax - 2, ay - 2, 4, 4);
                g.DrawLine(U.P(U.C(90, 92, 96), 1.4f), ax, ay, ax, ay - 12);
                g.FillEllipse(U.Br(U.C(220, 80, 60)), ax - 1.5f, ay - 14, 3, 3);
            }
            if (dr.Next(5) == 0 && roof.Width > 60 && roof.Height > 60)
            {
                float pw = 26f + (float)dr.NextDouble() * 16f;
                float ph = 16f + (float)dr.NextDouble() * 8f;
                float px = roof.Left + 8 + (float)dr.NextDouble() * (roof.Width - pw - 16);
                float py = roof.Top + 8 + (float)dr.NextDouble() * (roof.Height - ph - 16);
                g.FillRectangle(U.Br(U.C(52, 62, 88)), px, py, pw, ph);
                using (Pen p = new Pen(U.C(96, 132, 176), 0.9f))
                {
                    for (float lx = px + 3; lx < px + pw - 1; lx += 5)
                        g.DrawLine(p, lx, py + 2, lx, py + ph - 2);
                    for (float ly = py + 4; ly < py + ph - 1; ly += 6)
                        g.DrawLine(p, px + 2, ly, px + pw - 2, ly);
                }
            }
            if (dr.Next(6) == 0 && roof.Width > 54)
            {
                float gw = 22f + (float)dr.NextDouble() * 18f;
                float gh = 18f + (float)dr.NextDouble() * 12f;
                float gx = roof.Left + 8 + (float)dr.NextDouble() * (roof.Width - gw - 16);
                float gy = roof.Top + 8 + (float)dr.NextDouble() * (roof.Height - gh - 16);
                U.FillRound(g, U.Br(U.C(118, 148, 96)), new RectangleF(gx, gy, gw, gh), 3f);
                g.FillEllipse(U.Br(U.C(92, 124, 78)), gx + 4, gy + 4, 8, 7);
                g.FillEllipse(U.Br(U.C(136, 168, 108)), gx + gw - 12, gy + gh - 11, 7, 6);
            }
            g.Restore(st);
        }

        void DrawTree(Graphics g, float x, float y, float r, Random rr)
        {
            g.FillEllipse(U.Br(U.A(48, 0, 0, 0)), x - r * 0.9f + 5, y - r * 0.5f + 6, r * 2f, r * 1.6f);
            g.FillEllipse(U.Br(U.C(120, 90, 62)), x - 2.4f, y - 2.4f, 4.8f, 4.8f);
            Color c1 = U.C(66, 112, 64);
            Color c2 = U.C(85, 136, 74);
            Color c3 = U.C(104, 156, 88);
            g.FillEllipse(U.Br(c1), x - r, y - r * 1.02f, r * 2f, r * 2.05f);
            g.FillEllipse(U.Br(c2), x - r * 0.82f, y - r * 1.12f, r * 1.55f, r * 1.6f);
            g.FillEllipse(U.Br(c3), x - r * 0.5f, y - r * 0.95f, r * 0.95f, r * 0.9f);
            if (rr != null)
                for (int i = 0; i < 4; i++)
                {
                    float px = x + ((float)rr.NextDouble() - 0.5f) * r;
                    float py = y + ((float)rr.NextDouble() - 0.5f) * r;
                    g.FillEllipse(U.Br(U.A(70, 150, 185, 120)), px, py, 2.4f, 2.4f);
                }
        }

        void DrawBorderGreens(Graphics g)
        {
            Random rr = new Random(99);
            for (int k = 0; k < 130; k++)
            {
                float x, y;
                int side = rr.Next(4);
                float far = 6f + (float)rr.NextDouble() * 86f;
                if (side == 0) { x = far; y = (float)rr.NextDouble() * Size; }
                else if (side == 1) { x = Size - far; y = (float)rr.NextDouble() * Size; }
                else if (side == 2) { y = far; x = (float)rr.NextDouble() * Size; }
                else { y = Size - far; x = (float)rr.NextDouble() * Size; }
                if (OnRoad(x, y)) continue;
                DrawTree(g, x, y, 12f + (float)rr.NextDouble() * 12f, rr);
            }
        }

        void MakeMini()
        {
            Mini = new Bitmap(280, 280, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(Mini))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.DrawImage(Ground, new Rectangle(0, 0, 280, 280));
                g.FillRectangle(U.Br(U.A(90, 12, 18, 28)), 0, 0, 280, 280);
            }
        }
    }
}
