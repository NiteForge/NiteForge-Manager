using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace NiteForgeManager.Models
{
    public class CatalogManifest
    {
        [JsonProperty("schemaVersion")]
        public int SchemaVersion { get; set; } = 1;

        [JsonProperty("updatedAt")]
        public string UpdatedAt { get; set; }

        [JsonProperty("addons")]
        public List<CatalogAddon> Addons { get; set; } = new List<CatalogAddon>();
    }

    public class CatalogAddon
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("legacyIds")]
        public List<string> LegacyIds { get; set; } = new List<string>();

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("type")]
        public string Type { get; set; } // GenericPlugin, GameLibrary, MetadataProvider, DesktopTheme, FullscreenTheme

        [JsonProperty("category")]
        public string Category { get; set; } // plugin, theme, library

        [JsonProperty("version")]
        public string Version { get; set; }

        [JsonProperty("releaseDate")]
        public string ReleaseDate { get; set; }

        [JsonProperty("packageUrl")]
        public string PackageUrl { get; set; }

        [JsonProperty("fileSize")]
        public string FileSize { get; set; }

        [JsonProperty("repoUrl")]
        public string RepoUrl { get; set; }

        [JsonProperty("docsUrl")]
        public string DocsUrl { get; set; }

        [JsonProperty("iconUrl")]
        public string IconUrl { get; set; }

        [JsonProperty("description")]
        public string Description { get; set; }

        [JsonProperty("changelog")]
        public List<string> Changelog { get; set; } = new List<string>();
    }

    public enum AddonInstallStatus
    {
        NotInstalled,
        UpToDate,
        UpdateAvailable
    }

    public class AddonDisplayItem : INotifyPropertyChanged
    {
        private AddonInstallStatus status;
        private string installedVersion;
        private bool isBusy;
        private int downloadProgress;
        private string statusMessage;

        public CatalogAddon Addon { get; set; }

        public string Id => Addon?.Id ?? string.Empty;
        public string Name => Addon?.Name ?? string.Empty;
        public string Type => Addon?.Type ?? "GenericPlugin";
        public string Category => Addon?.Category ?? "plugin";
        public string LatestVersion => Addon?.Version ?? "0.0.0";
        public string ReleaseDate => Addon?.ReleaseDate ?? string.Empty;
        public string FileSize => Addon?.FileSize ?? string.Empty;
        public string Description => Addon?.Description ?? string.Empty;
        public string RepoUrl => Addon?.RepoUrl ?? string.Empty;
        public string DocsUrl => Addon?.DocsUrl ?? string.Empty;
        public string IconUrl => Addon?.IconUrl ?? string.Empty;
        public string PackageUrl => Addon?.PackageUrl ?? string.Empty;
        public bool IsTheme => string.Equals(Category, "theme", StringComparison.OrdinalIgnoreCase);

        public string LatestChangelogSummary
        {
            get
            {
                if (Addon?.Changelog == null || Addon.Changelog.Count == 0)
                {
                    return string.Empty;
                }
                return Addon.Changelog[0];
            }
        }

        public AddonInstallStatus Status
        {
            get => status;
            set
            {
                if (status != value)
                {
                    status = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsUpdateAvailable));
                    OnPropertyChanged(nameof(IsInstalled));
                    OnPropertyChanged(nameof(ActionButtonText));
                    OnPropertyChanged(nameof(VersionDisplay));
                    OnPropertyChanged(nameof(StatusBadgeText));
                }
            }
        }

        public string InstalledVersion
        {
            get => installedVersion;
            set
            {
                if (installedVersion != value)
                {
                    installedVersion = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(VersionDisplay));
                }
            }
        }

        public bool IsBusy
        {
            get => isBusy;
            set
            {
                if (isBusy != value)
                {
                    isBusy = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(CanAct));
                }
            }
        }

        public bool CanAct => !IsBusy;

        public int DownloadProgress
        {
            get => downloadProgress;
            set
            {
                if (downloadProgress != value)
                {
                    downloadProgress = value;
                    OnPropertyChanged();
                }
            }
        }

        public string StatusMessage
        {
            get => statusMessage;
            set
            {
                if (statusMessage != value)
                {
                    statusMessage = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasStatusMessage));
                }
            }
        }

        public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
        public bool IsUpdateAvailable => Status == AddonInstallStatus.UpdateAvailable;
        public bool IsInstalled => Status == AddonInstallStatus.UpToDate || Status == AddonInstallStatus.UpdateAvailable;

        public string VersionDisplay
        {
            get
            {
                if (Status == AddonInstallStatus.UpdateAvailable && !string.IsNullOrWhiteSpace(InstalledVersion))
                {
                    return $"v{InstalledVersion} -> v{LatestVersion}";
                }
                return $"v{LatestVersion}";
            }
        }

        public string StatusBadgeText
        {
            get
            {
                switch (Status)
                {
                    case AddonInstallStatus.UpdateAvailable: return "UPDATE";
                    case AddonInstallStatus.UpToDate: return "INSTALLED";
                    default: return "AVAILABLE";
                }
            }
        }

        public string ActionButtonText
        {
            get
            {
                switch (Status)
                {
                    case AddonInstallStatus.UpdateAvailable: return "Update";
                    case AddonInstallStatus.UpToDate: return "Reinstall";
                    default: return "Install";
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
