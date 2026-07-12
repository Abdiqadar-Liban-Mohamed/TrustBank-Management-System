using System;
using System.Configuration;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Bank_Managemenrt_System
{
    /// <summary>
    /// Keeps the local SQLite file synchronized through a shared JSON cloud blob
    /// so every PC sees the same users, balances, and dashboard totals.
    /// </summary>
    public static class CloudDbSync
    {
        private static readonly object Gate = new object();
        private static System.Threading.Timer _timer;
        private static long _localVersion;
        private static long _remoteVersion;
        private static bool _dirty;
        private static bool _busy;

        public static bool IsEnabled
        {
            get
            {
                var flag = ConfigurationManager.AppSettings["CloudSyncEnabled"];
                if (!string.Equals(flag, "true", StringComparison.OrdinalIgnoreCase))
                    return false;
                return !string.IsNullOrWhiteSpace(GetUrl());
            }
        }

        public static void Start()
        {
            if (!IsEnabled) return;
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            Pull(force: true);
            _timer = new System.Threading.Timer(_ => Tick(), null, 8000, 12000);
        }

        public static void Stop()
        {
            try { _timer?.Dispose(); } catch { }
            _timer = null;
            if (IsEnabled && _dirty)
                Push();
        }

        public static void NotifyLocalChanged()
        {
            if (!IsEnabled) return;
            _dirty = true;
            _localVersion = Math.Max(_localVersion, DateTime.UtcNow.Ticks);
            Task.Run(() =>
            {
                Thread.Sleep(1500);
                Push();
            });
        }

        public static void PullNow() => Pull(force: true);

        private static void Tick()
        {
            if (!IsEnabled || _busy) return;
            if (_dirty)
                Push();
            else
                Pull(force: false);
        }

        private static string GetUrl() => ConfigurationManager.AppSettings["CloudSyncUrl"]?.Trim();

        private static void Pull(bool force)
        {
            if (!IsEnabled) return;
            lock (Gate)
            {
                if (_busy) return;
                _busy = true;
            }

            try
            {
                var json = DownloadString("GET", GetUrl(), null);
                if (string.IsNullOrWhiteSpace(json)) return;

                var packet = Deserialize(json);
                if (packet == null || string.IsNullOrWhiteSpace(packet.DbBase64))
                    return;

                long remoteVer;
                long.TryParse(packet.Version, out remoteVer);
                if (!force && remoteVer > 0 && remoteVer <= _localVersion)
                    return;

                var bytes = Convert.FromBase64String(packet.DbBase64);
                if (bytes == null || bytes.Length < 50) return;

                var path = DatabaseConfig.GetDatabaseFilePath();
                DatabaseConfig.ClearCache();
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);

                var tmp = path + ".pull";
                File.WriteAllBytes(tmp, bytes);
                if (File.Exists(path))
                {
                    try { File.Replace(tmp, path, path + ".bak"); }
                    catch
                    {
                        File.Copy(tmp, path, true);
                        try { File.Delete(tmp); } catch { }
                    }
                }
                else
                {
                    File.Move(tmp, path);
                }

                _remoteVersion = remoteVer > 0 ? remoteVer : DateTime.UtcNow.Ticks;
                _localVersion = _remoteVersion;
                _dirty = false;
                DatabaseConfig.ClearCache();
            }
            catch
            {
                // Best-effort sync
            }
            finally
            {
                _busy = false;
            }
        }

        private static void Push()
        {
            if (!IsEnabled) return;
            lock (Gate)
            {
                if (_busy) return;
                _busy = true;
            }

            try
            {
                var path = DatabaseConfig.GetDatabaseFilePath();
                if (!File.Exists(path)) return;

                DatabaseConfig.ClearCache();
                byte[] bytes;
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var ms = new MemoryStream())
                {
                    fs.CopyTo(ms);
                    bytes = ms.ToArray();
                }
                if (bytes.Length < 50) return;

                var version = Math.Max(_localVersion, DateTime.UtcNow.Ticks).ToString();
                var payload = Serialize(new SyncPacket
                {
                    Version = version,
                    UpdatedAt = DateTime.UtcNow.ToString("o"),
                    DbBase64 = Convert.ToBase64String(bytes)
                });

                DownloadString("PUT", GetUrl(), payload);
                _remoteVersion = long.Parse(version);
                _localVersion = _remoteVersion;
                _dirty = false;
            }
            catch
            {
                // Retry later
            }
            finally
            {
                _busy = false;
            }
        }

        private static string DownloadString(string method, string url, string body)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = method;
            req.Timeout = 45000;
            req.UserAgent = "TrustBank/1.4";
            req.Accept = "application/json";
            if (body != null)
            {
                var data = Encoding.UTF8.GetBytes(body);
                req.ContentType = "application/json";
                req.ContentLength = data.Length;
                using (var stream = req.GetRequestStream())
                    stream.Write(data, 0, data.Length);
            }

            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var stream = resp.GetResponseStream())
            using (var reader = new StreamReader(stream ?? Stream.Null, Encoding.UTF8))
            {
                return reader.ReadToEnd();
            }
        }

        private static string Serialize(SyncPacket packet)
        {
            // Avoid System.Web.Extensions dependency: build JSON manually.
            var sb = new StringBuilder();
            sb.Append("{\"version\":\"");
            sb.Append(Escape(packet.Version));
            sb.Append("\",\"updatedAt\":\"");
            sb.Append(Escape(packet.UpdatedAt));
            sb.Append("\",\"dbBase64\":\"");
            sb.Append(Escape(packet.DbBase64));
            sb.Append("\"}");
            return sb.ToString();
        }

        private static SyncPacket Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            var packet = new SyncPacket();
            packet.Version = ExtractJsonString(json, "version");
            packet.UpdatedAt = ExtractJsonString(json, "updatedAt");
            packet.DbBase64 = ExtractJsonString(json, "dbBase64");
            return packet;
        }

        private static string ExtractJsonString(string json, string key)
        {
            var marker = "\"" + key + "\"";
            var idx = json.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return null;
            idx = json.IndexOf(':', idx + marker.Length);
            if (idx < 0) return null;
            idx = json.IndexOf('"', idx + 1);
            if (idx < 0) return null;
            var start = idx + 1;
            var sb = new StringBuilder();
            for (int i = start; i < json.Length; i++)
            {
                var c = json[i];
                if (c == '\\' && i + 1 < json.Length)
                {
                    var n = json[++i];
                    if (n == '"' || n == '\\' || n == '/') sb.Append(n);
                    else if (n == 'n') sb.Append('\n');
                    else if (n == 'r') sb.Append('\r');
                    else if (n == 't') sb.Append('\t');
                    else sb.Append(n);
                    continue;
                }
                if (c == '"') break;
                sb.Append(c);
            }
            return sb.ToString();
        }

        private static string Escape(string value)
        {
            if (value == null) return "";
            return value
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n");
        }

        private sealed class SyncPacket
        {
            public string Version { get; set; }
            public string UpdatedAt { get; set; }
            public string DbBase64 { get; set; }
        }
    }
}
