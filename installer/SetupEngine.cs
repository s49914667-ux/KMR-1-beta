using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace KMR1.Setup
{
    class SetupOptions
    {
        public bool Silent;
        public bool Uninstall;
        public bool DesktopShortcut = true;
        public bool StartMenuShortcut = true;
        public bool LaunchAfter = true;
        public bool LaunchExplicit;
        public string Dir;

        public static SetupOptions Parse(string[] args)
        {
            SetupOptions o = new SetupOptions();
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                string low = a.ToLowerInvariant();
                if (low == "/s" || low == "-s" || low == "--silent") o.Silent = true;
                else if (low == "/uninstall" || low == "--uninstall") o.Uninstall = true;
                else if (low == "/nodesktop") o.DesktopShortcut = false;
                else if (low == "/nostartmenu") o.StartMenuShortcut = false;
                else if (low == "/nolaunch") { o.LaunchAfter = false; o.LaunchExplicit = true; }
                else if (low == "/launch") { o.LaunchAfter = true; o.LaunchExplicit = true; }
                else if (low.StartsWith("/d="))
                {
                    string p = a.Substring(3).Trim().Trim('"');
                    if (p.Length > 0) o.Dir = Path.GetFullPath(p);
                }
            }
            // Тихая установка не должна неожиданно запускать игру.
            if (o.Silent && !o.LaunchExplicit) o.LaunchAfter = false;
            return o;
        }
    }

    static class Engine
    {
        public const string AppName = "КМР 1 (2D)";
        public const string Version = "v11122026";
        public const string GameFile = "КМР 1.exe";
        public const string ReadmeFile = "README.md";
        public const string UninstallFile = "Uninstall КМР 1.exe";
        public const string ShortcutName = "КМР 1 (2D).lnk";

        const string RegKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\KMR1-2D";
        const string GameRes = "KMR1.exe";
        const string ReadmeRes = "README.md";

        public static string DefaultDir
        {
            get
            {
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                return Path.Combine(Path.Combine(local, "Programs"), "KMR 1");
            }
        }

        public static string DesktopLnk
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), ShortcutName);
            }
        }

        public static string StartMenuLnk
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), ShortcutName);
            }
        }

        public static string SelfPath
        {
            get
            {
                try { return Assembly.GetExecutingAssembly().Location; }
                catch (Exception) { return null; }
            }
        }

        public static void Install(SetupOptions o, Action<int, string> report)
        {
            string dir = o.Dir;
            if (string.IsNullOrEmpty(dir)) dir = DefaultDir;
            dir = Path.GetFullPath(dir);

            Report(report, 5, "Создание папки...");
            Directory.CreateDirectory(dir);

            string game = Path.Combine(dir, GameFile);
            if (IsRunning(game)) throw new IOException("Игра уже запущена из этой папки. Закройте её и повторите установку.");

            Report(report, 18, "Распаковка игры...");
            Extract(GameRes, game);

            Report(report, 46, "Запись файлов...");
            try { Extract(ReadmeRes, Path.Combine(dir, ReadmeFile)); }
            catch (Exception) { }

            Report(report, 60, "Подготовка удаления...");
            CopySelf(Path.Combine(dir, UninstallFile));

            Report(report, 74, "Создание ярлыков...");
            if (o.DesktopShortcut) MakeShortcut(DesktopLnk, game, dir);
            else TryDelete(DesktopLnk);

            if (o.StartMenuShortcut) MakeShortcut(StartMenuLnk, game, dir);
            else TryDelete(StartMenuLnk);

            Report(report, 88, "Регистрация в системе...");
            WriteRegistry(dir, game);

            Report(report, 100, "Готово");
        }

        public static void Uninstall(Action<int, string> report)
        {
            Report(report, 8, "Удаление ярлыков...");
            TryDelete(DesktopLnk);
            TryDelete(StartMenuLnk);

            Report(report, 32, "Очистка реестра...");
            try { Registry.CurrentUser.DeleteSubKeyTree(RegKey, false); }
            catch (Exception) { }

            string dir = InstalledDir();
            if (dir != null)
            {
                Report(report, 55, "Удаление файлов...");
                TryDelete(Path.Combine(dir, GameFile));
                TryDelete(Path.Combine(dir, ReadmeFile));
                TryDelete(Path.Combine(dir, "icon.ico"));
            }

            Report(report, 90, "Завершение...");
        }

        // Удаляет папку установки и сам установщик после выхода из процесса.
        public static void ScheduleCleanup(string dir)
        {
            string self = SelfPath;
            if (string.IsNullOrEmpty(self)) return;
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.Append("/c ping 127.0.0.1 -n 3 >nul");
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                {
                    sb.Append(" & del /f /q \"");
                    sb.Append(Path.Combine(dir, UninstallFile));
                    sb.Append("\" 2>nul & rd /s /q \"");
                    sb.Append(dir);
                    sb.Append("\"");
                }
                else
                {
                    sb.Append(" & del /f /q \"");
                    sb.Append(self);
                    sb.Append("\"");
                }

                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", sb.ToString());
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                Process.Start(psi);
            }
            catch (Exception) { }
        }

        public static string InstalledDir()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RegKey))
                {
                    if (k != null)
                    {
                        object v = k.GetValue("InstallLocation");
                        string s = v as string;
                        if (!string.IsNullOrEmpty(s) && Directory.Exists(s)) return s;
                    }
                }
            }
            catch (Exception) { }

            string own = null;
            try { own = Path.GetDirectoryName(SelfPath); }
            catch (Exception) { }
            return own;
        }

        public static bool IsInstalled()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RegKey))
                {
                    return k != null;
                }
            }
            catch (Exception) { return false; }
        }

        public static void LaunchGame(string dir)
        {
            string game = Path.Combine(dir, GameFile);
            if (!File.Exists(game)) return;
            ProcessStartInfo psi = new ProcessStartInfo(game);
            psi.WorkingDirectory = dir;
            Process.Start(psi);
        }

        // ---------------- helpers ----------------

        static void Report(Action<int, string> report, int p, string text)
        {
            if (report != null) report(p, text);
        }

        static void Extract(string resName, string dest)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream(resName))
            {
                if (s == null) throw new InvalidOperationException("В установщике нет файла: " + resName);
                using (FileStream fs = new FileStream(dest, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    byte[] buf = new byte[65536];
                    int n;
                    while ((n = s.Read(buf, 0, buf.Length)) > 0) fs.Write(buf, 0, n);
                }
            }
        }

        static void CopySelf(string dest)
        {
            string self = SelfPath;
            if (string.IsNullOrEmpty(self)) return;
            if (string.Equals(Path.GetFullPath(self), Path.GetFullPath(dest), StringComparison.OrdinalIgnoreCase)) return;
            try { File.Copy(self, dest, true); }
            catch (IOException) { }   // уже запущен другой установщик из этой папки
        }

        static bool IsRunning(string exePath)
        {
            try
            {
                string name = Path.GetFileNameWithoutExtension(exePath);
                Process[] all = Process.GetProcessesByName(name);
                for (int i = 0; i < all.Length; i++)
                {
                    try
                    {
                        string p = all[i].MainModule.FileName;
                        if (string.Equals(Path.GetFullPath(p), Path.GetFullPath(exePath), StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                    catch (Exception) { }
                    finally { all[i].Dispose(); }
                }
            }
            catch (Exception) { }
            return false;
        }

        static void WriteRegistry(string dir, string game)
        {
            long size = 0;
            try
            {
                string[] names = { GameFile, ReadmeFile, UninstallFile };
                for (int i = 0; i < names.Length; i++)
                {
                    string f = Path.Combine(dir, names[i]);
                    if (File.Exists(f)) size += new FileInfo(f).Length;
                }
            }
            catch (Exception) { }

            string uninst = Path.Combine(dir, UninstallFile);

            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RegKey))
            {
                if (k == null) return;
                k.SetValue("DisplayName", AppName, RegistryValueKind.String);
                k.SetValue("DisplayVersion", Version, RegistryValueKind.String);
                k.SetValue("Publisher", "КМР", RegistryValueKind.String);
                k.SetValue("Comments", "Городская 2D-игра", RegistryValueKind.String);
                k.SetValue("DisplayIcon", game + ",0", RegistryValueKind.String);
                k.SetValue("InstallLocation", dir, RegistryValueKind.String);
                k.SetValue("UninstallString", "\"" + uninst + "\" /uninstall", RegistryValueKind.String);
                k.SetValue("QuietUninstallString", "\"" + uninst + "\" /uninstall /S", RegistryValueKind.String);
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                k.SetValue("EstimatedSize", (int)Math.Max(1, size / 1024), RegistryValueKind.DWord);
            }
        }

        static void MakeShortcut(string lnk, string target, string workDir)
        {
            object shell = null;
            object sc = null;
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                if (t == null) return;
                shell = Activator.CreateInstance(t);
                sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
                Type st = sc.GetType();
                st.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { target });
                st.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { workDir });
                st.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { target + ",0" });
                st.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { AppName + " " + Version });
                st.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
            }
            catch (Exception) { }
            finally
            {
                if (sc != null) { try { Marshal.ReleaseComObject(sc); } catch (Exception) { } }
                if (shell != null) { try { Marshal.ReleaseComObject(shell); } catch (Exception) { } }
            }
        }

        public static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.SetAttributes(path, FileAttributes.Normal); }
            catch (Exception) { }
            try { if (File.Exists(path)) File.Delete(path); }
            catch (Exception) { }
        }
    }
}
