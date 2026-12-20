using NiteForgeManager.Services;
using Playnite.SDK;
using Playnite.SDK.Data;
using System.Collections.Generic;

namespace NiteForgeManager.Settings
{
    public class NiteForgeManagerSettings : ObservableObject
    {
        public const string DefaultFeedUrl = "https://niteforge.dev/catalog.json";

        private bool checkUpdatesOnStartup = true;
        private bool showUpdateNotifications = true;
        private bool includePenumbraThemes = true;
        private string feedUrl = DefaultFeedUrl;

        public bool CheckUpdatesOnStartup
        {
            get => checkUpdatesOnStartup;
            set => SetValue(ref checkUpdatesOnStartup, value);
        }

        public bool ShowUpdateNotifications
        {
            get => showUpdateNotifications;
            set => SetValue(ref showUpdateNotifications, value);
        }

        public bool IncludePenumbraThemes
        {
            get => includePenumbraThemes;
            set => SetValue(ref includePenumbraThemes, value);
        }

        public string FeedUrl
        {
            get => feedUrl;
            set => SetValue(ref feedUrl, value);
        }
    }

    public class NiteForgeManagerSettingsViewModel : ObservableObject, ISettings
    {
        private readonly NiteForgeManager plugin;
        private NiteForgeManagerSettings editingClone;
        private NiteForgeManagerSettings settings;

        public NiteForgeManagerSettings Settings
        {
            get => settings;
            set => SetValue(ref settings, value);
        }

        public RelayCommand ResetFeedUrlCommand { get; }

        public NiteForgeManagerSettingsViewModel(NiteForgeManager plugin)
        {
            this.plugin = plugin;
            var saved = plugin.LoadPluginSettings<NiteForgeManagerSettings>();
            Settings = saved ?? new NiteForgeManagerSettings();
            if (string.IsNullOrWhiteSpace(Settings.FeedUrl))
            {
                Settings.FeedUrl = NiteForgeManagerSettings.DefaultFeedUrl;
            }

            ResetFeedUrlCommand = new RelayCommand(() =>
            {
                Settings.FeedUrl = NiteForgeManagerSettings.DefaultFeedUrl;
            });
        }

        public void BeginEdit()
        {
            editingClone = Serialization.GetClone(Settings);
        }

        public void CancelEdit()
        {
            Settings = editingClone;
        }

        public void EndEdit()
        {
            plugin.SavePluginSettings(Settings);
        }

        public bool VerifySettings(out List<string> errors)
        {
            errors = new List<string>();
            if (!PackageInstallerService.IsAllowedUrl(Settings.FeedUrl))
            {
                errors.Add("Catalog Feed URL must start with https://niteforge.dev/ or https://github.com/NiteForge/.");
            }
            return errors.Count == 0;
        }
    }
}
