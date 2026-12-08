using System;
using System.Threading;
using System.Windows.Forms;

namespace MouseBattery
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            int at = Array.IndexOf(args, "--swap-update");
            if (at >= 0)
            {
                // Started as administrator by an update, only to swap the new .exe in.
                Environment.ExitCode = at + 1 < args.Length ? Updater.SwapFromCommandLine(args[at + 1]) : 1;
                return;
            }

            Updater.CleanUp();
            bool isFirstInstance;
            using (var single = new Mutex(true, @"Local\MouseBattery.SingleInstance", out isFirstInstance))
            {
                if (!isFirstInstance && Array.IndexOf(args, "--updated") >= 0)
                {
                    // Started by an update: the old copy is closing; wait for it.
                    try
                    {
                        isFirstInstance = single.WaitOne(TimeSpan.FromSeconds(20));
                    }
                    catch (AbandonedMutexException)
                    {
                        isFirstInstance = true;
                    }
                }

                if (!isFirstInstance)
                {
                    return; // Already running in the tray.
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayApp());
            }
        }
    }
}
