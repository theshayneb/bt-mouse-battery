using System;
using System.Threading;
using System.Windows.Forms;

namespace MouseBattery
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool isFirstInstance;
            using (new Mutex(true, @"Local\MouseBattery.SingleInstance", out isFirstInstance))
            {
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
