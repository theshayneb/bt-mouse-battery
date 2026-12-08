using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MouseBattery
{
    /// <summary>
    /// Updates from GitHub Releases, in the app. A running .exe can be renamed, so: download to the temp folder,
    /// rename X.exe to "X.exe.old", copy the new one to X.exe (as administrator if the folder needs it), start it
    /// with --updated (it waits for this one to close), exit. The .old file is deleted at the next start.
    /// </summary>
    internal static class Updater
    {
        private const string Repo = "theshayneb/bt-mouse-battery";
        private const string AssetName = "MouseBattery.exe";

        internal sealed class Release
        {
            public Release(Version version, string url)
            {
                Version = version;
                Url = url;
            }

            public Version Version { get; }
            public string Url { get; }
        }

        private static string ExePath
        {
            get { return Process.GetCurrentProcess().MainModule.FileName; }
        }

        internal static Version Current
        {
            get { return Normal(typeof(Updater).Assembly.GetName().Version ?? new Version(0, 0)); }
        }

        /// <summary>The newest release if it's newer than this copy, else null. Throws when GitHub can't be reached.</summary>
        internal static async Task<Release> CheckAsync()
        {
            using (var http = Client())
            {
                string json = await http.GetStringAsync("https://api.github.com/repos/" + Repo + "/releases/latest");
                return Parse(json, AssetName, Current);
            }
        }

        internal static Release Parse(string json, string assetName, Version current)
        {
            var tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"v?([0-9]+(?:\\.[0-9]+){1,3})\"");
            var url = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]*/" + Regex.Escape(assetName) + ")\"");
            Version version;
            if (!tag.Success || !url.Success || !Version.TryParse(tag.Groups[1].Value, out version))
            {
                return null;
            }
            return Normal(version) > Normal(current) ? new Release(Normal(version), url.Groups[1].Value) : null;
        }

        private static Version Normal(Version v)
        {
            return new Version(v.Major, v.Minor, Math.Max(v.Build, 0), Math.Max(v.Revision, 0));
        }

        /// <summary>
        /// Downloads the release and puts it in this .exe's place, then starts it. The caller exits next.
        /// The download goes to the temp folder first. If this .exe lives somewhere only administrators
        /// can change (such as Program Files), the swap runs as administrator, which shows one UAC prompt.
        /// </summary>
        internal static async Task InstallAsync(Release release)
        {
            string exe = ExePath;
            string folder = Path.GetDirectoryName(exe);
            string download = Path.Combine(Path.GetTempPath(),
                "MouseBattery-" + release.Version.ToString(3) + "-" + Guid.NewGuid().ToString("N") + ".exe");
            using (var http = Client())
            {
                byte[] bytes = await http.GetByteArrayAsync(release.Url);
                if (!LooksLikeProgram(bytes))
                {
                    throw new IOException("The download isn't a program.");
                }
                File.WriteAllBytes(download, bytes);
            }
            try
            {
                if (CanWriteIn(folder))
                {
                    Swap(download, exe);
                }
                else if (!await RunElevatedAsync("--swap-update \"" + download + "\""))
                {
                    throw new IOException("Mouse Battery is in " + folder +
                        ", which needs administrator permission to update, and the update didn't get it.");
                }
            }
            finally
            {
                try { File.Delete(download); } catch (Exception) { }
            }
            Process.Start(new ProcessStartInfo(exe, "--updated") { UseShellExecute = false });
        }

        /// <summary>Run as administrator by <see cref="InstallAsync"/>: puts the downloaded copy in place of this .exe.</summary>
        internal static int SwapFromCommandLine(string download)
        {
            try
            {
                if (!LooksLikeProgram(File.ReadAllBytes(download)))
                {
                    throw new IOException("The download isn't a program.");
                }
                Swap(download, ExePath);
                return 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Couldn't update Mouse Battery:\n\n" + ex.Message, "Mouse Battery",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }

        /// <summary>A running .exe can be renamed but not overwritten: move it aside, then copy the new one in.</summary>
        private static void Swap(string download, string exe)
        {
            string old = exe + ".old";
            if (File.Exists(old))
            {
                File.Delete(old);
            }
            File.Move(exe, old);
            try
            {
                File.Copy(download, exe);
            }
            catch
            {
                File.Move(old, exe); // put this one back
                throw;
            }
        }

        /// <summary>Starts this .exe again as administrator (one UAC prompt) and waits for it.</summary>
        private static async Task<bool> RunElevatedAsync(string arguments)
        {
            var psi = new ProcessStartInfo(ExePath, arguments) { UseShellExecute = true, Verb = "runas" };
            try
            {
                using (Process p = Process.Start(psi))
                {
                    if (p == null)
                    {
                        return false;
                    }
                    await Task.Run(() => p.WaitForExit());
                    return p.ExitCode == 0;
                }
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
            {
                return false; // "No" at the UAC prompt
            }
        }

        private static bool CanWriteIn(string folder)
        {
            string probe = Path.Combine(folder, ".mousebattery-write-test-" + Guid.NewGuid().ToString("N"));
            try
            {
                File.WriteAllBytes(probe, new byte[0]);
                File.Delete(probe);
                return true;
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException)
            {
                return false;
            }
        }

        private static bool LooksLikeProgram(byte[] bytes)
        {
            return bytes.Length >= 10000 && bytes[0] == 'M' && bytes[1] == 'Z';
        }

        /// <summary>At start: the copy an update replaced is no longer running, so it can go.</summary>
        internal static void CleanUp()
        {
            try { File.Delete(ExePath + ".old"); } catch (Exception) { }
            try { File.Delete(ExePath + ".new"); } catch (Exception) { }
        }

        private static HttpClient Client()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("app-updater/1.0");
            return http;
        }
    }
}
