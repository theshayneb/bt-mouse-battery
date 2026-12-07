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
