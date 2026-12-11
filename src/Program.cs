using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KMR1
{
    static class Program
    {
        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main(string[] args)
        {
            try { SetProcessDPIAware(); }
            catch (Exception) { }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args.Length > 0 && args[0] == "--shots")
            {
                GameForm f = new GameForm();
                f.CaptureShots(args.Length > 1 ? args[1] : "shots");
                return;
            }
            if (args.Length > 0 && args[0] == "--sim")
            {
                float secs = 20f;
                if (args.Length > 1) secs = float.Parse(args[1], CultureInfo.InvariantCulture);
                GameForm f = new GameForm();
                f.RunSim(secs, args.Length > 2 ? args[2] : "sim.txt");
                return;
            }
            if (args.Length > 0 && args[0] == "--collide")
            {
                GameForm f = new GameForm();
                f.RunCollisionTest(args.Length > 1 ? args[1] : "collide.txt");
                return;
            }

            Application.Run(new GameForm());
        }
    }
}
