using System;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MouseBattery
{
    /// <summary>Settings kept in HKCU\Software\MouseBattery. No files are written.</summary>
    internal sealed class Settings
    {
        private const string KeyPath = @"Software\MouseBattery";
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "MouseBattery";

        public int Threshold = 20;   // 0 = alerts off
        public string DeviceId;      // null = pick automatically

        public static Settings Load()
        {
            var s = new Settings();
            bool firstRun;
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(KeyPath))
            {
                firstRun = key == null;
                if (key != null)
                {
                    object t = key.GetValue("Threshold");
                    if (t is int)
                    {
                        s.Threshold = Math.Max(0, Math.Min(100, (int)t));
                    }
                    s.DeviceId = key.GetValue("DeviceId") as string;
                }
            }

            if (firstRun)
            {
                StartWithWindows = true; // on by default, as in the mock-up
                s.Save();
            }
            else if (StartWithWindows)
            {
                StartWithWindows = true; // refresh the path in case the .exe moved
            }

            return s;
        }

        public void Save()
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(KeyPath))
            {
                key.SetValue("Threshold", Threshold, RegistryValueKind.DWord);
                if (string.IsNullOrEmpty(DeviceId))
                {
                    key.DeleteValue("DeviceId", false);
                }
                else
                {
                    key.SetValue("DeviceId", DeviceId);
                }
            }
        }

        public static bool StartWithWindows
        {
            get
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath))
                {
                    return key != null && key.GetValue(RunValueName) != null;
                }
            }
            set
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                {
                    if (value)
                    {
                        key.SetValue(RunValueName, "\"" + Application.ExecutablePath + "\"");
                    }
                    else
                    {
                        key.DeleteValue(RunValueName, false);
                    }
                }
            }
        }

        public static bool LightTaskbar
        {
            get
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object v = key == null ? null : key.GetValue("SystemUsesLightTheme");
                    return v is int && (int)v == 1;
                }
            }
        }
    }
}
