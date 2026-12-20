using Newtonsoft.Json;
using NiteForgeManager.Models;
using Playnite.SDK;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace NiteForgeManager.Services
{
    public class CatalogService
    {
        private static readonly ILogger Logger = LogManager.GetLogger();
        private static readonly HttpClient Http = CreateHttpClient();
        private static readonly Regex YamlIdRegex = new Regex(@"^\s*Id\s*:\s*([^\r\n#]+)", RegexOptions.Multiline | RegexOptions.Compiled);
        private static readonly Regex YamlVersionRegex = new Regex(@"^\s*Version\s*:\s*([^\r\n#]+)", RegexOptions.Multiline | RegexOptions.Compiled);

        private readonly string configPath;
        private readonly string cacheFilePath;

        public CatalogService(string playniteConfigPath, string pluginUserDataPath)
        {
            configPath = playniteConfigPath;
            cacheFilePath = Path.Combine(pluginUserDataPath, "catalog_cache.json");
        }

        private static HttpClient CreateHttpClient()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("NiteForgeManager/1.0.0 (Playnite)");
            return client;
        }

        public async Task<CatalogManifest> FetchCatalogAsync(string feedUrl)
        {
            if (!PackageInstallerService.IsAllowedUrl(feedUrl))
            {
                throw new InvalidOperationException("Feed URL must point to https://niteforge.dev or https://github.com/NiteForge.");
            }

            try
            {
                var separator = feedUrl.Contains("?") ? "&" : "?";
                var cacheBustUrl = $"{feedUrl}{separator}t={DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
                var json = await Http.GetStringAsync(cacheBustUrl).ConfigureAwait(false);
                var manifest = JsonConvert.DeserializeObject<CatalogManifest>(json);
                if (manifest?.Addons != null)
                {
                    try
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(cacheFilePath));
                        File.WriteAllText(cacheFilePath, json);
                    }
                    catch { }
                    return manifest;
                }
            }
            catch (Exception ex)
            {
                Logger.Warn(ex, $"NiteForge Manager: failed to fetch live catalog from {feedUrl}, trying cache.");
            }

            if (File.Exists(cacheFilePath))
            {
                var cachedJson = File.ReadAllText(cacheFilePath);
                var cached = JsonConvert.DeserializeObject<CatalogManifest>(cachedJson);
                if (cached?.Addons != null)
                {
                    return cached;
                }
            }

            throw new Exception("Unable to load NiteForge catalog. Please check your internet connection.");
        }

        public Dictionary<string, string> ScanInstalledAddons()
        {
            var installed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(configPath) || !Directory.Exists(configPath))
            {
                return installed;
            }

            ScanManifestFolder(Path.Combine(configPath, "Extensions"), "extension.yaml", installed);
            ScanManifestFolder(Path.Combine(configPath, "Themes", "Desktop"), "theme.yaml", installed);
            ScanManifestFolder(Path.Combine(configPath, "Themes", "Fullscreen"), "theme.yaml", installed);

            return installed;
        }

        private static void ScanManifestFolder(string rootDir, string manifestName, Dictionary<string, string> target)
        {
            if (!Directory.Exists(rootDir))
            {
                return;
            }

            foreach (var subDir in Directory.GetDirectories(rootDir))
            {
                var manifestPath = Path.Combine(subDir, manifestName);
                if (!File.Exists(manifestPath))
                {
                    continue;
                }

                try
                {
                    var text = File.ReadAllText(manifestPath);
                    var idMatch = YamlIdRegex.Match(text);
                    var verMatch = YamlVersionRegex.Match(text);
                    if (idMatch.Success && verMatch.Success)
                    {
                        var id = idMatch.Groups[1].Value.Trim().Trim('\'', '"');
                        var ver = verMatch.Groups[1].Value.Trim().Trim('\'', '"');
                        if (!string.IsNullOrEmpty(id))
                        {
                            target[id] = ver;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Logger.Warn(ex, $"NiteForge Manager: failed reading {manifestPath}");
                }
            }
        }

        public List<AddonDisplayItem> BuildDisplayItems(CatalogManifest manifest, Dictionary<string, string> installed, bool includeThemes)
        {
            var list = new List<AddonDisplayItem>();
            if (manifest?.Addons == null)
            {
                return list;
            }

            foreach (var addon in manifest.Addons)
            {
                if (!includeThemes && string.Equals(addon.Category, "theme", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string localVer = null;
                if (!string.IsNullOrEmpty(addon.Id) && installed.TryGetValue(addon.Id, out var found))
                {
                    localVer = found;
                }
                else if (addon.LegacyIds != null)
                {
                    foreach (var leg in addon.LegacyIds)
                    {
                        if (!string.IsNullOrEmpty(leg) && installed.TryGetValue(leg, out var legVer))
                        {
                            localVer = legVer;
                            break;
                        }
                    }
                }

                var status = AddonInstallStatus.NotInstalled;
                if (!string.IsNullOrWhiteSpace(localVer))
                {
                    status = IsNewerVersion(addon.Version, localVer)
                        ? AddonInstallStatus.UpdateAvailable
                        : AddonInstallStatus.UpToDate;
                }

                list.Add(new AddonDisplayItem
                {
                    Addon = addon,
                    InstalledVersion = localVer,
                    Status = status
                });
            }

            // Sort: Updates first, then Installed, then Available (alphabetical within each group)
            list.Sort((a, b) =>
            {
                int Rank(AddonInstallStatus s) => s == AddonInstallStatus.UpdateAvailable ? 0 : (s == AddonInstallStatus.UpToDate ? 1 : 2);
                int r = Rank(a.Status).CompareTo(Rank(b.Status));
                return r != 0 ? r : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });

            return list;
        }

        public static bool IsNewerVersion(string remoteVersion, string localVersion)
        {
            if (TryParseCleanVersion(remoteVersion, out var r) && TryParseCleanVersion(localVersion, out var l))
            {
                return r > l;
            }
            return !string.Equals(remoteVersion?.Trim(), localVersion?.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        private static bool TryParseCleanVersion(string raw, out Version parsed)
        {
            parsed = null;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }
            var clean = raw.Trim().TrimStart('v', 'V');
            var dash = clean.IndexOf('-');
            if (dash > 0)
            {
                clean = clean.Substring(0, dash);
            }
            return Version.TryParse(clean, out parsed);
        }
    }
}
