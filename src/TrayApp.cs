using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MouseBattery
{
    internal sealed class TrayApp : ApplicationContext
    {
        private const int CheckEveryMinutes = 5;
        private const int FinalAlertAt = 10;
        private const int ResetMargin = 5; // alerts re-arm once the level climbs this far above the threshold
        private static readonly int[] ThresholdChoices = { 0, 10, 15, 20, 25, 30 };

        private readonly Settings settings = Settings.Load();
        private readonly NotifyIcon tray;
        private readonly ContextMenuStrip menu;
        private readonly ToolStripMenuItem header;
        private readonly ToolStripMenuItem alertMenu;
        private readonly ToolStripMenuItem deviceMenu;
        private readonly ToolStripMenuItem startupItem;
        private readonly Timer timer;
        private readonly ToolStripMenuItem updateItem;
        private readonly Timer updateTimer;
        private Updater.Release update;

        private List<BatteryDevice> devices = new List<BatteryDevice>();
        private BatteryDevice current;
        private DateTime? lastRead;
        private int minutesSinceCheck;
        private bool alertedAtThreshold;
        private bool alertedFinal;
        private bool lightTaskbar = Settings.LightTaskbar;
        private Icon icon;

        public TrayApp()
        {
            ApplyMenuTheme();

            header = new ToolStripMenuItem { Enabled = false };
            var refresh = new ToolStripMenuItem("Refresh now", null, (s, e) => Refresh());
            alertMenu = new ToolStripMenuItem("Low-battery alert");
            deviceMenu = new ToolStripMenuItem("Choose device");
            startupItem = new ToolStripMenuItem("Start with Windows", null, (s, e) =>
            {
                Settings.StartWithWindows = !Settings.StartWithWindows;
            });
            updateItem = new ToolStripMenuItem("Check for updates", null, async (s, e) => await UpdateFromMenu());
            var exit = new ToolStripMenuItem("Exit", null, (s, e) => Exit());

            menu = new ContextMenuStrip();
            menu.Items.AddRange(new ToolStripItem[]
            {
                header,
                new ToolStripSeparator(),
                refresh,
                alertMenu,
                deviceMenu,
                startupItem,
                updateItem,
                new ToolStripSeparator(),
                exit,
            });
            menu.Opening += (s, e) => UpdateMenu();

            tray = new NotifyIcon { ContextMenuStrip = menu, Visible = true };
            tray.MouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    Refresh();
                }
            };

            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

            timer = new Timer { Interval = 60 * 1000 };
            timer.Tick += (s, e) =>
            {
                if (++minutesSinceCheck >= CheckEveryMinutes)
                {
                    Refresh();
                }
                else
                {
                    UpdateTooltip();
                }
            };
            timer.Start();

            // In-app updates: a little after start, and once a day after that.
            tray.BalloonTipClicked += async (s, e) =>
            {
                if (update != null && tray.BalloonTipTitle == UpdateTitle)
                {
                    await InstallUpdate(update);
                }
            };
            updateTimer = new Timer { Interval = 15 * 1000 };
            updateTimer.Tick += async (s, e) =>
            {
                updateTimer.Interval = 24 * 60 * 60 * 1000;
                await CheckForUpdate(true);
            };
            updateTimer.Start();

            Refresh();
        }

        private void Refresh()
        {
            minutesSinceCheck = 0;
            try
            {
                devices = BatteryReader.ReadAll();
            }
            catch (Exception)
            {
                devices = new List<BatteryDevice>();
            }

            BatteryDevice previous = current;
            current = PickDevice();
            if (current != null)
            {
                lastRead = DateTime.Now;
            }
            if (current == null || previous == null || current.Id != previous.Id)
            {
                alertedAtThreshold = false;
                alertedFinal = false;
            }

            UpdateIcon();
            UpdateTooltip();
            CheckAlerts();
        }

        private BatteryDevice PickDevice()
        {
            if (!string.IsNullOrEmpty(settings.DeviceId))
            {
                BatteryDevice saved = devices.FirstOrDefault(d => d.Id == settings.DeviceId);
                if (saved != null)
                {
                    return saved;
                }
            }
            return devices.FirstOrDefault(d => d.Name.IndexOf("mouse", StringComparison.OrdinalIgnoreCase) >= 0)
                   ?? devices.FirstOrDefault();
        }

        private void CheckAlerts()
        {
            if (current == null || settings.Threshold <= 0)
            {
                return;
            }

            int level = current.Level;
            if (level > settings.Threshold + ResetMargin)
            {
                alertedAtThreshold = false; // charged or new batteries
                alertedFinal = false;
                return;
            }

            if (!alertedAtThreshold && level <= settings.Threshold)
            {
                alertedAtThreshold = true;
                alertedFinal = level <= FinalAlertAt; // don't fire twice in a row
                ShowAlert(level);
            }
            else if (!alertedFinal && settings.Threshold > FinalAlertAt && level <= FinalAlertAt)
            {
                alertedFinal = true;
                ShowAlert(level);
            }
        }

        private void ShowAlert(int level)
        {
            tray.ShowBalloonTip(
                10000,
                "Mouse battery low: " + level + "%",
                "Your Bluetooth mouse is getting low. Charge it or swap the batteries soon.",
                ToolTipIcon.Warning);
        }

        private const string UpdateTitle = "Mouse Battery update";

        /// <summary>Looks for a newer release; tells you with a note by the clock (click it to update).</summary>
        private async Task CheckForUpdate(bool quiet)
        {
            try
            {
                update = await Updater.CheckAsync();
            }
            catch (Exception)
            {
                if (!quiet)
                {
                    MessageBox.Show("Couldn't reach GitHub to check for updates.", "Mouse Battery");
                }
                return;
            }
            if (update != null)
            {
                updateItem.Text = "Update to " + update.Version.ToString(3);
                tray.ShowBalloonTip(10000, UpdateTitle,
                    "Version " + update.Version.ToString(3) + " is ready. Click here to update.", ToolTipIcon.Info);
            }
            else if (!quiet)
            {
                MessageBox.Show("Mouse Battery " + Updater.Current.ToString(3) + " is the newest version.", "Mouse Battery");
            }
        }

        private async Task UpdateFromMenu()
        {
            if (update == null)
            {
                await CheckForUpdate(false);
            }
            else
            {
                await InstallUpdate(update);
            }
        }

        private async Task InstallUpdate(Updater.Release release)
        {
            updateItem.Text = "Updating…";
            updateItem.Enabled = false;
            try
            {
                await Updater.InstallAsync(release);
                Exit(); // the new copy is starting
            }
            catch (Exception ex)
            {
                updateItem.Text = "Update to " + release.Version.ToString(3);
                updateItem.Enabled = true;
                MessageBox.Show("The update didn't work: " + ex.Message, "Mouse Battery");
            }
        }

        private void UpdateIcon()
        {
            Icon old = icon;
            icon = IconRenderer.Render(current == null ? (int?)null : current.Level, lightTaskbar);
            tray.Icon = icon;
            if (old != null)
            {
                old.Dispose();
            }
        }

        private void UpdateTooltip()
        {
            string text;
            if (current == null)
            {
                text = "Mouse Battery\nNo Bluetooth battery found";
            }
            else
            {
                text = Shorten(current.Name, 36) + ": " + current.Level + "%\nUpdated " + Ago(lastRead);
            }
            tray.Text = text.Length > 63 ? text.Substring(0, 63) : text; // NotifyIcon limit
        }

        private void UpdateMenu()
        {
            header.Text = current == null
                ? "No Bluetooth battery found"
                : Shorten(current.Name, 40) + ": " + current.Level + "%";

            alertMenu.DropDownItems.Clear();
            foreach (int t in ThresholdChoices)
            {
                int value = t;
                var item = new ToolStripMenuItem(value == 0 ? "Off" : value + "%")
                {
                    Checked = settings.Threshold == value,
                };
                item.Click += (s, e) =>
                {
                    settings.Threshold = value;
                    settings.Save();
                    alertedAtThreshold = false;
                    alertedFinal = false;
                    CheckAlerts();
                };
                alertMenu.DropDownItems.Add(item);
            }

            deviceMenu.DropDownItems.Clear();
            if (devices.Count == 0)
            {
                deviceMenu.DropDownItems.Add(new ToolStripMenuItem("No devices report a battery") { Enabled = false });
            }
            foreach (BatteryDevice d in devices)
            {
                BatteryDevice device = d;
                var item = new ToolStripMenuItem(Shorten(device.Name, 40) + " (" + device.Level + "%)")
                {
                    Checked = current != null && current.Id == device.Id,
                };
                item.Click += (s, e) =>
                {
                    settings.DeviceId = device.Id;
                    settings.Save();
                    Refresh();
                };
                deviceMenu.DropDownItems.Add(item);
            }

            startupItem.Checked = Settings.StartWithWindows;
        }

        private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            bool light = Settings.LightTaskbar;
            if (light != lightTaskbar)
            {
                lightTaskbar = light;
                ApplyMenuTheme();
                UpdateIcon();
            }
        }

        private void ApplyMenuTheme()
        {
            ToolStripManager.Renderer = lightTaskbar
                ? (ToolStripRenderer)new ToolStripProfessionalRenderer()
                : new DarkMenuRenderer();
        }

        private void Exit()
        {
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            timer.Stop();
            timer.Dispose();
            updateTimer.Stop();
            updateTimer.Dispose();
            tray.Visible = false;
            tray.Dispose();
            menu.Dispose();
            if (icon != null)
            {
                icon.Dispose();
            }
            ExitThread();
        }

        private static string Shorten(string s, int max)
        {
            return s.Length <= max ? s : s.Substring(0, max - 1) + "…";
        }

        private static string Ago(DateTime? when)
        {
            if (!when.HasValue)
            {
                return "never";
            }
            int minutes = (int)(DateTime.Now - when.Value).TotalMinutes;
            if (minutes < 1)
            {
                return "just now";
            }
            if (minutes < 60)
            {
                return minutes == 1 ? "1 min ago" : minutes + " min ago";
            }
            int hours = minutes / 60;
            return hours == 1 ? "1 hour ago" : hours + " hours ago";
        }
    }
}
