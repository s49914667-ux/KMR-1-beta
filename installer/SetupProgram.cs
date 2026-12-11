using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KMR1.Setup
{
    static class SetupProgram
    {
        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main(string[] args)
        {
            try { SetProcessDPIAware(); }
            catch (Exception) { }

            SetupOptions o = SetupOptions.Parse(args);

            if (o.Uninstall)
            {
                RunUninstall(o);
                return;
            }
            if (o.Silent)
            {
                RunSilent(o);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SetupForm(o));
        }

        static void RunSilent(SetupOptions o)
        {
            try
            {
                Engine.Install(o, null);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка установки: " + ex.Message, Engine.AppName,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                Environment.Exit(1);
            }

            if (o.LaunchAfter)
            {
                string dir = string.IsNullOrEmpty(o.Dir) ? Engine.DefaultDir : o.Dir;
                try { Engine.LaunchGame(dir); }
                catch (Exception) { }
            }

            Environment.Exit(0);
        }

        static void RunUninstall(SetupOptions o)
        {
            if (!o.Silent)
            {
                DialogResult r = MessageBox.Show(
                    "Удалить «" + Engine.AppName + "» с компьютера?",
                    Engine.AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r != DialogResult.Yes) return;
            }

            string dir = Engine.InstalledDir();
            try
            {
                Engine.Uninstall(null);
            }
            catch (Exception ex)
            {
                if (!o.Silent)
                    MessageBox.Show("Ошибка удаления: " + ex.Message, Engine.AppName,
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                Environment.Exit(1);
            }

            if (!o.Silent)
                MessageBox.Show("«" + Engine.AppName + "» удалена.", Engine.AppName,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

            Engine.ScheduleCleanup(dir);
            Environment.Exit(0);
        }
    }
}
