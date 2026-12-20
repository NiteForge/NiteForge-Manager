using NiteForgeManager.Models;
using Playnite.SDK;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace NiteForgeManager.Views
{
    public partial class NiteForgeManagerView : UserControl
    {
        private static readonly ILogger Logger = LogManager.GetLogger();
        private readonly NiteForgeManager plugin;
        private readonly ObservableCollection<AddonDisplayItem> visibleItems = new ObservableCollection<AddonDisplayItem>();
        private List<AddonDisplayItem> allItems = new List<AddonDisplayItem>();
        private string activeFilter = "all";

        public NiteForgeManagerView(NiteForgeManager plugin)
        {
            InitializeComponent();
            this.plugin = plugin;
            AddonsList.ItemsSource = visibleItems;
            LoadHeaderLogo();
            Loaded += async (_, __) =>
            {
                try
                {
                    await RefreshCatalogAsync();
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "NiteForge Manager: unhandled error in Loaded handler.");
                }
            };
        }

        private void LoadHeaderLogo()
        {
            try
            {
                var iconPath = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? string.Empty, "icon.png");
                if (File.Exists(iconPath))
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.UriSource = new Uri(iconPath, UriKind.Absolute);
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();
                    bmp.Freeze();
                    LogoImage.Source = bmp;
                }
            }
            catch { }
        }

        public async Task RefreshCatalogAsync()
        {
            RefreshButton.IsEnabled = false;
            SummaryText.Text = "Checking NiteForge catalog...";

            try
            {
                var settings = plugin.SettingsViewModel.Settings;
                var manifest = await plugin.CatalogService.FetchCatalogAsync(settings.FeedUrl);
                var installed = plugin.CatalogService.ScanInstalledAddons();
                allItems = plugin.CatalogService.BuildDisplayItems(manifest, installed, settings.IncludePenumbraThemes);

                var updatesCount = allItems.Count(i => i.IsUpdateAvailable);
                var installedCount = allItems.Count(i => i.IsInstalled);
                SummaryText.Text = $"{updatesCount} update{(updatesCount == 1 ? "" : "s")} available  ·  {installedCount} installed  ·  {allItems.Count} total in catalog";

                TabUpdates.Content = $"Updates ({updatesCount})";
                ApplyFilter();
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "NiteForge Manager: failed refreshing catalog.");
                SummaryText.Text = $"Failed to load catalog: {ex.Message}";
                visibleItems.Clear();
                EmptyStateText.Text = $"Could not load catalog.\n{ex.Message}";
                EmptyStateText.Visibility = Visibility.Visible;
            }
            finally
            {
                RefreshButton.IsEnabled = true;
            }
        }

        private void ApplyFilter()
        {
            if (visibleItems == null)
            {
                return;
            }

            var query = SearchBox?.Text?.Trim() ?? string.Empty;
            IEnumerable<AddonDisplayItem> filtered = allItems;

            switch (activeFilter)
            {
                case "updates":
                    filtered = filtered.Where(i => i.IsUpdateAvailable);
                    break;
                case "installed":
                    filtered = filtered.Where(i => i.IsInstalled);
                    break;
                case "plugins":
                    filtered = filtered.Where(i => !i.IsTheme);
                    break;
                case "themes":
                    filtered = filtered.Where(i => i.IsTheme);
                    break;
            }

            if (!string.IsNullOrEmpty(query))
            {
                filtered = filtered.Where(i =>
                    (i.Name?.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (i.Description?.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (i.Type?.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0));
            }

            visibleItems.Clear();
            foreach (var item in filtered)
            {
                visibleItems.Add(item);
            }

            EmptyStateText.Text = activeFilter == "updates"
                ? "All installed NiteForge extensions are up to date."
                : "No matching extensions found.";
            EmptyStateText.Visibility = visibleItems.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private async void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            await RefreshCatalogAsync();
        }

        private void FilterTab_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton rb && rb.Tag is string tag)
            {
                activeFilter = tag;
                ApplyFilter();
            }
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            SearchPlaceholder.Visibility = string.IsNullOrEmpty(SearchBox.Text) ? Visibility.Visible : Visibility.Collapsed;
            ApplyFilter();
        }

        private async void InstallOrUpdateButton_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is Button btn) || !(btn.Tag is AddonDisplayItem item))
            {
                return;
            }

            item.IsBusy = true;
            item.DownloadProgress = 0;
            item.StatusMessage = $"Downloading {item.Name} v{item.LatestVersion}...";

            var progress = new Progress<int>(p =>
            {
                item.DownloadProgress = p;
                item.StatusMessage = $"Downloading... {p}%";
            });

            try
            {
                await plugin.InstallerService.DownloadAndLaunchInstallerAsync(item, progress);
                item.DownloadProgress = 100;
                item.StatusMessage = "Handed off to Playnite installer — confirm the Playnite prompt and restart to apply.";
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"NiteForge Manager: failed installing {item.Name}");
                item.StatusMessage = $"Error: {ex.Message}";
                plugin.PlayniteApi.Dialogs.ShowErrorMessage($"Failed to download {item.Name}:\n{ex.Message}", "NiteForge Manager");
            }
            finally
            {
                item.IsBusy = false;
            }
        }

        private void OpenRepoButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string url && Services.PackageInstallerService.IsAllowedUrl(url))
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
        }

        private void WebsiteButton_Click(object sender, RoutedEventArgs e)
        {
            Process.Start(new ProcessStartInfo("https://niteforge.dev") { UseShellExecute = true });
        }
    }
}
