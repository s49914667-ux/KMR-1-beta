using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using KMR1;

namespace KMR1.Setup
{
    class Hit
    {
        public RectangleF R;
        public int Id;
        public Hit(RectangleF r, int id) { R = r; Id = id; }
        public Hit(float x, float y, float w, float h, int id) { R = new RectangleF(x, y, w, h); Id = id; }
    }

    class SetupForm : Form
    {
        const int VW = 720;
        const int VH = 480;

        const int IdInstall = 1, IdCancel = 2, IdBrowse = 3, IdDesk = 4, IdMenu = 5,
                  IdLaunch = 6, IdPlay = 7, IdFolder = 8, IdClose = 9, IdRetry = 10;

        enum St { Preview, Working, Done, Error }

        // Шрифты заданы в пикселях: холст 720x480 масштабируется целиком.
        static readonly Font FLabel = new Font("Segoe UI", 12.5f, FontStyle.Regular, GraphicsUnit.Pixel);
        static readonly Font FText = new Font("Segoe UI", 13.5f, FontStyle.Regular, GraphicsUnit.Pixel);
        static readonly Font FSmall = new Font("Segoe UI", 11.5f, FontStyle.Regular, GraphicsUnit.Pixel);
        static readonly Font FH1 = new Font("Segoe UI", 22f, FontStyle.Bold, GraphicsUnit.Pixel);
        static readonly Font FPath = new Font("Segoe UI", 13f, FontStyle.Regular, GraphicsUnit.Pixel);

        readonly SetupOptions opt;
        readonly List<Hit> hits = new List<Hit>();

        St state = St.Preview;
        string dir;
        bool chkDesk = true;
        bool chkMenu = true;
        bool chkLaunch = true;
        int progress;
        string status = "";
        string errText = "";
        bool installing;
        string gamePath;
        int hot;

        public SetupForm(SetupOptions o)
        {
            opt = o;
            dir = string.IsNullOrEmpty(o.Dir) ? Engine.DefaultDir : o.Dir;
            chkDesk = o.DesktopShortcut;
            chkMenu = o.StartMenuShortcut;
            chkLaunch = o.LaunchAfter;

            Text = "Установка — " + Engine.AppName + " " + Engine.Version;
            ClientSize = new Size(VW, VH);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(5, 8, 14);
            AutoScaleMode = AutoScaleMode.None;
            KeyPreview = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            UpdateStyles();

            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch (Exception) { }
        }

        // ---------------- масштабирование ----------------

        Rectangle CanvasRect()
        {
            float s = Math.Min(ClientSize.Width / (float)VW, ClientSize.Height / (float)VH);
            if (s <= 0f) s = 1f;
            int w = (int)Math.Round(VW * s);
            int h = (int)Math.Round(VH * s);
            return new Rectangle((ClientSize.Width - w) / 2, (ClientSize.Height - h) / 2, w, h);
        }

        PointF ToLogical(Point pt)
        {
            Rectangle cr = CanvasRect();
            float s = cr.Width / (float)VW;
            if (s <= 0f) s = 1f;
            return new PointF((pt.X - cr.X) / s, (pt.Y - cr.Y) / s);
        }

        int HitTest(Point client)
        {
            PointF p = ToLogical(client);
            for (int i = 0; i < hits.Count; i++)
                if (hits[i].R.Contains(p)) return hits[i].Id;
            return 0;
        }

        // ---------------- отрисовка ----------------

        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Color.FromArgb(4, 6, 11));

            Rectangle cr = CanvasRect();
            float s = cr.Width / (float)VW;
            GraphicsState gs = g.Save();
            g.TranslateTransform(cr.X, cr.Y);
            g.ScaleTransform(s, s);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            hits.Clear();
            PaintCanvas(g);

            g.Restore(gs);
        }

        void PaintCanvas(Graphics g)
        {
            using (LinearGradientBrush b = new LinearGradientBrush(
                new Rectangle(0, 0, VW, VH), Color.FromArgb(13, 20, 34), Color.FromArgb(3, 5, 10), 90f))
            {
                g.FillRectangle(b, 0, 0, VW, VH);
            }

            using (GraphicsPath gp = new GraphicsPath())
            {
                gp.AddEllipse(360 - 330, 96 - 190, 660, 380);
                using (PathGradientBrush pg = new PathGradientBrush(gp))
                {
                    pg.CenterColor = Color.FromArgb(54, 60, 140, 240);
                    pg.SurroundColors = new Color[] { Color.FromArgb(0, 40, 100, 200) };
                    g.FillPath(pg, gp);
                }
            }

            using (Pen p = new Pen(Color.FromArgb(11, 120, 170, 220), 1f))
            {
                for (int x = 0; x <= VW; x += 48) g.DrawLine(p, x, 0, x, VH);
                for (int y = 0; y <= VH; y += 48) g.DrawLine(p, 0, y, VW, y);
            }

            RectangleF logo = Art.DrawLogo(g, 360, 82, 286, 1f, true);
            U.Text(g, "Установка игры · " + Engine.Version, FLabel, U.Br(Color.FromArgb(168, 140, 184, 228)),
                new RectangleF(0, logo.Bottom + 12, VW, 24), StringAlignment.Center, StringAlignment.Center);

            switch (state)
            {
                case St.Preview: PaintPreview(g); break;
                case St.Working: PaintWorking(g); break;
                case St.Done: PaintDone(g); break;
                default: PaintError(g); break;
            }

            U.Text(g, Engine.AppName + " · " + Engine.Version + " · © 2026", FSmall,
                U.Br(Color.FromArgb(110, 128, 158, 196)),
                new RectangleF(0, VH - 30, VW, 22), StringAlignment.Center, StringAlignment.Center);
        }

        void DrawCard(Graphics g, RectangleF r)
        {
            U.Shadow(g, r, 16f, 0, 9, 95);
            using (LinearGradientBrush b = new LinearGradientBrush(
                r, Color.FromArgb(235, 16, 24, 40), Color.FromArgb(235, 9, 14, 24), 90f))
            using (GraphicsPath p = U.Round(r, 16f)) g.FillPath(b, p);
            using (Pen pen = new Pen(Color.FromArgb(105, 72, 112, 165), 1.4f))
            using (GraphicsPath p = U.Round(r, 16f)) g.DrawPath(pen, p);
        }

        void DrawChk(Graphics g, float x, float y, bool on, string text, int id)
        {
            bool hov = hot == id;
            Art.DrawCheck(g, x, y, on);
            U.Text(g, text, FText, U.Br(hov ? Color.FromArgb(240, 246, 255) : Color.FromArgb(198, 214, 232)),
                new RectangleF(x + 32, y - 3, 560, 26), StringAlignment.Near, StringAlignment.Center);
            hits.Add(new Hit(x - 8, y - 10, 580, 40, id));
        }

        void PaintPreview(Graphics g)
        {
            RectangleF card = new RectangleF(40, 180, 640, 212);
            DrawCard(g, card);

            U.Text(g, "Папка установки", FLabel, U.Br(Color.FromArgb(150, 132, 176, 222)),
                new RectangleF(62, 194, 400, 20), StringAlignment.Near, StringAlignment.Center);

            RectangleF path = new RectangleF(62, 218, 466, 42);
            using (GraphicsPath p = U.Round(path, 9f)) g.FillPath(U.Br(Color.FromArgb(225, 8, 13, 22)), p);
            using (Pen pen = new Pen(Color.FromArgb(120, 70, 106, 152), 1.3f))
            using (GraphicsPath p = U.Round(path, 9f)) g.DrawPath(pen, p);
            U.Text(g, dir, FPath, U.Br(Color.FromArgb(230, 206, 222, 240)),
                new RectangleF(path.X + 14, path.Y, path.Width - 28, path.Height), StringAlignment.Near, StringAlignment.Center);

            RectangleF browse = new RectangleF(540, 218, 118, 42);
            Art.DrawButton(g, browse, "Изменить...", false, hot == IdBrowse, true);
            hits.Add(new Hit(browse, IdBrowse));

            DrawChk(g, 62, 280, chkDesk, "Создать ярлык на рабочем столе", IdDesk);
            DrawChk(g, 62, 308, chkMenu, "Добавить в меню «Пуск»", IdMenu);
            DrawChk(g, 62, 336, chkLaunch, "Запустить игру после установки", IdLaunch);

            U.Text(g, "Установка для текущего пользователя — права администратора не нужны.", FSmall,
                U.Br(Color.FromArgb(105, 122, 152, 190)), new RectangleF(62, 364, 600, 18), StringAlignment.Near, StringAlignment.Center);

            RectangleF bInstall = new RectangleF(430, 400, 250, 46);
            Art.DrawButton(g, bInstall, "Установить", true, hot == IdInstall, true);
            hits.Add(new Hit(bInstall, IdInstall));

            RectangleF bCancel = new RectangleF(300, 400, 116, 46);
            Art.DrawButton(g, bCancel, "Отмена", false, hot == IdCancel, true);
            hits.Add(new Hit(bCancel, IdCancel));
        }

        void PaintWorking(Graphics g)
        {
            DrawCard(g, new RectangleF(40, 180, 640, 206));

            U.Text(g, "Установка...", FH1, U.Br(Color.FromArgb(240, 244, 252)),
                new RectangleF(62, 198, 600, 34), StringAlignment.Near, StringAlignment.Center);

            RectangleF tr = new RectangleF(62, 256, 596, 16);
            using (GraphicsPath p = U.Round(tr, 8f)) g.FillPath(U.Br(Color.FromArgb(210, 16, 24, 38)), p);

            float w = Math.Max(16f, tr.Width * (progress / 100f));
            RectangleF fill = new RectangleF(tr.X, tr.Y, w, tr.Height);
            using (LinearGradientBrush lb = new LinearGradientBrush(fill, U.C(94, 200, 255), U.C(58, 128, 246), 0f))
            using (GraphicsPath p = U.Round(fill, 8f)) g.FillPath(lb, p);

            U.Text(g, progress + "%", FLabel, U.Br(Color.FromArgb(190, 168, 200, 236)),
                new RectangleF(tr.Right - 70, tr.Y - 26, 70, 20), StringAlignment.Far, StringAlignment.Center);

            U.Text(g, status, FText, U.Br(Color.FromArgb(190, 150, 184, 222)),
                new RectangleF(62, 290, 596, 24), StringAlignment.Near, StringAlignment.Center);

            U.Text(g, "Пожалуйста, подождите.", FSmall, U.Br(Color.FromArgb(105, 122, 152, 190)),
                new RectangleF(62, 328, 596, 20), StringAlignment.Near, StringAlignment.Center);
        }

        void PaintDone(Graphics g)
        {
            DrawCard(g, new RectangleF(40, 180, 640, 206));

            RectangleF c = new RectangleF(70, 224, 62, 62);
            using (LinearGradientBrush b = new LinearGradientBrush(c, U.C(74, 214, 150), U.C(26, 158, 104), 90f))
            using (GraphicsPath p = U.Round(c, 31f)) g.FillPath(b, p);
            using (Pen pen = new Pen(U.A(240, 255, 255, 255), 5f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLines(pen, new PointF[] {
                    new PointF(c.X + 15, c.Y + 32),
                    new PointF(c.X + 26, c.Y + 43),
                    new PointF(c.X + 47, c.Y + 18) });
            }

            U.Text(g, "Игра установлена", FH1, U.Br(Color.FromArgb(245, 248, 255)),
                new RectangleF(152, 224, 500, 34), StringAlignment.Near, StringAlignment.Center);
            U.Text(g, Engine.GameFile + " · " + Engine.Version, FText, U.Br(Color.FromArgb(170, 154, 190, 228)),
                new RectangleF(152, 262, 500, 24), StringAlignment.Near, StringAlignment.Center);
            U.Text(g, dir, FPath, U.Br(Color.FromArgb(220, 176, 200, 232)),
                new RectangleF(152, 290, 500, 24), StringAlignment.Near, StringAlignment.Center);

            RectangleF bPlay = new RectangleF(464, 400, 216, 46);
            Art.DrawButton(g, bPlay, "Играть", true, hot == IdPlay, true);
            hits.Add(new Hit(bPlay, IdPlay));

            RectangleF bFolder = new RectangleF(292, 400, 162, 46);
            Art.DrawButton(g, bFolder, "Открыть папку", false, hot == IdFolder, true);
            hits.Add(new Hit(bFolder, IdFolder));

            RectangleF bClose = new RectangleF(186, 400, 96, 46);
            Art.DrawButton(g, bClose, "Закрыть", false, hot == IdClose, true);
            hits.Add(new Hit(bClose, IdClose));
        }

        void PaintError(Graphics g)
        {
            DrawCard(g, new RectangleF(40, 180, 640, 206));

            U.Text(g, "Не удалось установить", FH1, U.Br(Color.FromArgb(255, 132, 132)),
                new RectangleF(62, 198, 600, 34), StringAlignment.Near, StringAlignment.Center);

            using (Font f = new Font("Segoe UI", 13.5f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Near;
                sf.LineAlignment = StringAlignment.Near;
                sf.Trimming = StringTrimming.EllipsisWord;
                g.DrawString(errText, f, U.Br(Color.FromArgb(212, 186, 202, 222)),
                    new RectangleF(62, 240, 596, 96), sf);
            }

            RectangleF bRetry = new RectangleF(430, 400, 250, 46);
            Art.DrawButton(g, bRetry, "Повторить", true, hot == IdRetry, true);
            hits.Add(new Hit(bRetry, IdRetry));

            RectangleF bClose = new RectangleF(300, 400, 116, 46);
            Art.DrawButton(g, bClose, "Закрыть", false, hot == IdClose, true);
            hits.Add(new Hit(bClose, IdClose));
        }

        // ---------------- взаимодействие ----------------

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int id = HitTest(e.Location);
            if (id != hot)
            {
                hot = id;
                Cursor = id != 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hot != 0) { hot = 0; Cursor = Cursors.Default; Invalidate(); }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;

            int id = HitTest(e.Location);
            switch (id)
            {
                case IdCancel:
                case IdClose:
                    if (!installing) Close();
                    break;
                case IdBrowse:
                    Browse();
                    break;
                case IdDesk:
                    chkDesk = !chkDesk;
                    Invalidate();
                    break;
                case IdMenu:
                    chkMenu = !chkMenu;
                    Invalidate();
                    break;
                case IdLaunch:
                    chkLaunch = !chkLaunch;
                    Invalidate();
                    break;
                case IdInstall:
                    StartInstall();
                    break;
                case IdRetry:
                    state = St.Preview;
                    errText = "";
                    Invalidate();
                    break;
                case IdPlay:
                    Play();
                    break;
                case IdFolder:
                    OpenFolder();
                    break;
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape && !installing) Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (installing) { e.Cancel = true; return; }
            base.OnFormClosing(e);
        }

        void Browse()
        {
            using (FolderBrowserDialog f = new FolderBrowserDialog())
            {
                f.Description = "Выберите папку для установки «" + Engine.AppName + "»";
                f.ShowNewFolderButton = true;
                try { f.SelectedPath = dir; }
                catch (Exception) { }
                if (f.ShowDialog(this) == DialogResult.OK && !string.IsNullOrEmpty(f.SelectedPath))
                {
                    dir = f.SelectedPath;
                    Invalidate();
                }
            }
        }

        void StartInstall()
        {
            if (installing) return;
            installing = true;
            state = St.Working;
            progress = 0;
            status = "Подготовка...";
            hot = 0;
            Invalidate();

            opt.Dir = dir;
            opt.DesktopShortcut = chkDesk;
            opt.StartMenuShortcut = chkMenu;
            opt.LaunchAfter = chkLaunch;

            Thread t = new Thread(InstallThread);
            t.IsBackground = true;
            t.Start();
        }

        void InstallThread()
        {
            try
            {
                Engine.Install(opt, Report);
                gamePath = Path.Combine(opt.Dir, Engine.GameFile);
                Report(100, "Готово");
                BeginInvoke(new MethodInvoker(delegate
                {
                    installing = false;
                    state = St.Done;
                    Invalidate();
                    if (opt.LaunchAfter) Play();
                }));
            }
            catch (Exception ex)
            {
                string text = Friendly(ex);
                BeginInvoke(new MethodInvoker(delegate
                {
                    installing = false;
                    state = St.Error;
                    errText = text;
                    Invalidate();
                }));
            }
        }

        void Report(int p, string s)
        {
            try
            {
                BeginInvoke(new MethodInvoker(delegate
                {
                    progress = p;
                    status = s;
                    Invalidate();
                }));
            }
            catch (Exception) { }
        }

        static string Friendly(Exception ex)
        {
            if (ex is UnauthorizedAccessException)
                return "Нет доступа к выбранной папке. Выберите папку в своём профиле или запустите установщик от имени администратора.";
            if (ex is IOException)
                return string.IsNullOrEmpty(ex.Message) ? "Не удалось записать файлы. Проверьте, не запущена ли игра." : ex.Message;
            return "Произошла ошибка: " + ex.Message;
        }

        void Play()
        {
            try
            {
                string game = !string.IsNullOrEmpty(gamePath) ? gamePath : Path.Combine(dir, Engine.GameFile);
                if (File.Exists(game))
                {
                    ProcessStartInfo psi = new ProcessStartInfo(game);
                    psi.WorkingDirectory = Path.GetDirectoryName(game);
                    Process.Start(psi);
                }
            }
            catch (Exception) { }
            Close();
        }

        void OpenFolder()
        {
            try
            {
                string d = !string.IsNullOrEmpty(gamePath) ? Path.GetDirectoryName(gamePath) : dir;
                if (Directory.Exists(d)) Process.Start("explorer.exe", "\"" + d + "\"");
            }
            catch (Exception) { }
        }
    }
}
