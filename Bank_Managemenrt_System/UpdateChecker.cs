using System;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Bank_Managemenrt_System
{
    /// <summary>
    /// Checks the Netlify update feed and offers a silent reinstall when a newer Setup.exe is available.
    /// </summary>
    public static class UpdateChecker
    {
        private const string DefaultFeedUrl = "https://trusstbank.netlify.app/updates/latest.json";

        public static void CheckInBackground(IWin32Window owner = null)
        {
            Task.Run(() =>
            {
                try
                {
                    CheckAndPrompt(owner);
                }
                catch
                {
                    // Updates are best-effort; never block login.
                }
            });
        }

        public static void CheckAndPrompt(IWin32Window owner = null)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            var feedUrl = ConfigurationManager.AppSettings["UpdateFeedUrl"];
            if (string.IsNullOrWhiteSpace(feedUrl))
                feedUrl = DefaultFeedUrl;
            if (string.Equals(feedUrl, "off", StringComparison.OrdinalIgnoreCase))
                return;

            var info = FetchLatest(feedUrl);
            if (info == null || string.IsNullOrWhiteSpace(info.Version) || string.IsNullOrWhiteSpace(info.SetupUrl))
                return;

            var current = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0);
            if (!Version.TryParse(NormalizeVersion(info.Version), out var remote))
                return;
            if (remote <= current)
                return;

            var notes = string.IsNullOrWhiteSpace(info.Notes) ? "" : "\r\n\r\n" + info.Notes.Trim();
            var message =
                "A new version of TrustBank is available.\r\n\r\n" +
                "Current: " + current + "\r\n" +
                "Latest:  " + remote + notes +
                "\r\n\r\nDownload and install the update now?\r\n" +
                "(Your SQLite data file will be kept.)";

            DialogResult answer = DialogResult.No;
            void Ask()
            {
                answer = MessageBox.Show(owner, message, "TrustBank Update",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            }

            if (owner is Control c && c.InvokeRequired)
                c.Invoke((Action)Ask);
            else if (Application.OpenForms.Count > 0 && Application.OpenForms[0].InvokeRequired)
                Application.OpenForms[0].Invoke((Action)Ask);
            else
                Ask();

            if (answer != DialogResult.Yes)
                return;

            void RunUpdate()
            {
                ApplyUpdate(info.SetupUrl, owner);
            }

            if (owner is Control ctrl && ctrl.InvokeRequired)
                ctrl.Invoke((Action)RunUpdate);
            else if (Application.OpenForms.Count > 0 && Application.OpenForms[0].InvokeRequired)
                Application.OpenForms[0].Invoke((Action)RunUpdate);
            else
                RunUpdate();
        }

        private static void ApplyUpdate(string setupUrl, IWin32Window owner)
        {
            var tempSetup = Path.Combine(Path.GetTempPath(), "TrustBank_Setup_" + Guid.NewGuid().ToString("N") + ".exe");
            try
            {
                using (var client = new WebClient())
                {
                    client.Headers[HttpRequestHeader.UserAgent] = "TrustBank/" +
                        (Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0));
                    client.DownloadFile(setupUrl, tempSetup);
                }

                var psi = new ProcessStartInfo
                {
                    FileName = tempSetup,
                    Arguments = "/SILENT /NORESTART /CLOSEAPPLICATIONS /RESTARTAPPLICATIONS",
                    UseShellExecute = true
                };
                Process.Start(psi);
                Application.Exit();
            }
            catch (Exception ex)
            {
                try { if (File.Exists(tempSetup)) File.Delete(tempSetup); } catch { }
                void ShowErr()
                {
                    MessageBox.Show(owner,
                        "Could not download or start the update.\r\n\r\n" + ex.Message +
                        "\r\n\r\nYou can also download the latest installer from:\r\nhttps://trusstbank.netlify.app/",
                        "Update Failed",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
                if (owner is Control c && c.InvokeRequired)
                    c.Invoke((Action)ShowErr);
                else
                    ShowErr();
            }
        }

        private static UpdateInfo FetchLatest(string feedUrl)
        {
            using (var client = new WebClient())
            {
                client.Headers[HttpRequestHeader.UserAgent] = "TrustBank/" +
                    (Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0));
                client.Headers[HttpRequestHeader.Accept] = "application/json";
                var json = client.DownloadString(feedUrl);
                return ParseJson(json);
            }
        }

        /// <summary>Minimal JSON parse without external dependencies (version, setupUrl, notes).</summary>
        internal static UpdateInfo ParseJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;

            return new UpdateInfo
            {
                Version = ExtractJsonString(json, "version"),
                SetupUrl = ExtractJsonString(json, "setupUrl") ?? ExtractJsonString(json, "url"),
                Notes = ExtractJsonString(json, "notes")
            };
        }

        private static string ExtractJsonString(string json, string key)
        {
            var patterns = new[]
            {
                "\"" + key + "\"",
                "'" + key + "'"
            };

            foreach (var pattern in patterns)
            {
                var keyIdx = json.IndexOf(pattern, StringComparison.OrdinalIgnoreCase);
                if (keyIdx < 0) continue;

                var colon = json.IndexOf(':', keyIdx + pattern.Length);
                if (colon < 0) continue;

                var i = colon + 1;
                while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
                if (i >= json.Length) continue;

                char quote = json[i];
                if (quote != '"' && quote != '\'') continue;
                i++;
                var start = i;
                while (i < json.Length && json[i] != quote)
                {
                    if (json[i] == '\\' && i + 1 < json.Length) i += 2;
                    else i++;
                }
                if (i > start)
                    return json.Substring(start, i - start).Replace("\\/", "/").Replace("\\\"", "\"");
            }

            return null;
        }

        private static string NormalizeVersion(string version)
        {
            version = version.Trim().TrimStart('v', 'V');
            var parts = version.Split('.');
            if (parts.Length == 1) return version + ".0.0.0";
            if (parts.Length == 2) return version + ".0.0";
            if (parts.Length == 3) return version + ".0";
            return version;
        }

        internal sealed class UpdateInfo
        {
            public string Version { get; set; }
            public string SetupUrl { get; set; }
            public string Notes { get; set; }
        }
    }
}
