using NiteForgeManager.Models;
using Playnite.SDK;
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace NiteForgeManager.Services
{
    public class PackageInstallerService
    {
        private static readonly ILogger Logger = LogManager.GetLogger();
        private static readonly HttpClient Http = CreateHttpClient();

        private static readonly string[] AllowedPrefixes =
        {
            "https://niteforge.dev/",
            "https://github.com/NiteForge/",
            "https://github.com/gOOvER/",
            "https://raw.githubusercontent.com/NiteForge/"
        };

        private static HttpClient CreateHttpClient()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var handler = new HttpClientHandler { AllowAutoRedirect = true };
            var client = new HttpClient(handler) { Timeout = TimeSpan.FromMinutes(3) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("NiteForgeManager/1.0.0 (Playnite)");
            return client;
        }

        public static bool IsAllowedUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return false;
            }
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            {
                return false;
            }
            return AllowedPrefixes.Any(prefix => url.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        }

        public async Task<string> DownloadAndLaunchInstallerAsync(AddonDisplayItem item, IProgress<int> progress)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.PackageUrl))
            {
                throw new ArgumentException("Package URL is missing.");
            }

            if (!IsAllowedUrl(item.PackageUrl))
            {
                throw new InvalidOperationException("Blocked untrusted package URL. Only official NiteForge / GitHub packages are allowed.");
            }

            var ext = item.IsTheme ? ".pthm" : ".pext";
            var safeName = SanitizeFileName($"{item.Id}_{item.LatestVersion}{ext}");
            var tempDir = Path.Combine(Path.GetTempPath(), "NiteForgeManager");
            Directory.CreateDirectory(tempDir);
            var targetPath = Path.Combine(tempDir, safeName);

            using (var response = await Http.GetAsync(item.PackageUrl, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                var totalBytes = response.Content.Headers.ContentLength ?? -1L;

                using (var srcStream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                using (var dstStream = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true))
                {
                    var buffer = new byte[81920];
                    long totalRead = 0;
                    int read;
                    while ((read = await srcStream.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false)) > 0)
                    {
                        await dstStream.WriteAsync(buffer, 0, read).ConfigureAwait(false);
                        totalRead += read;
                        if (totalBytes > 0)
                        {
                            progress?.Report((int)Math.Min(100, (totalRead * 100L) / totalBytes));
                        }
                    }
                }
            }

            ValidatePackageArchive(targetPath, item.IsTheme);
            LaunchPlayniteInstaller(targetPath);
            return targetPath;
        }

        private static void ValidatePackageArchive(string packagePath, bool isTheme)
        {
            var expectedManifest = isTheme ? "theme.yaml" : "extension.yaml";
            using (var archive = ZipFile.OpenRead(packagePath))
            {
                var hasManifest = archive.Entries.Any(e =>
                    string.Equals(e.FullName.Replace('\\', '/'), expectedManifest, StringComparison.OrdinalIgnoreCase));
                if (!hasManifest)
                {
                    try { File.Delete(packagePath); } catch { }
                    throw new InvalidDataException($"Downloaded package is missing {expectedManifest} in archive root.");
                }
            }
        }

        private static void LaunchPlayniteInstaller(string packagePath)
        {
            var playniteExe = Process.GetCurrentProcess().MainModule?.FileName;
            if (!string.IsNullOrEmpty(playniteExe) && File.Exists(playniteExe))
            {
                Logger.Info($"NiteForge Manager: launching Playnite installer (--installext) for {packagePath}");
                Process.Start(new ProcessStartInfo
                {
                    FileName = playniteExe,
                    Arguments = $"--installext \"{packagePath}\"",
                    UseShellExecute = false
                });
            }
            else
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = packagePath,
                    UseShellExecute = true
                });
            }
        }

        private static string SanitizeFileName(string name)
        {
            foreach (var c in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(c, '_');
            }
            return name;
        }
    }
}
