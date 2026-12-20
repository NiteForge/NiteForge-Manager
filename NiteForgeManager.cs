using NiteForgeManager.Models;
using NiteForgeManager.Services;
using NiteForgeManager.Settings;
using NiteForgeManager.Views;
using Playnite.SDK;
using Playnite.SDK.Events;
using Playnite.SDK.Plugins;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace NiteForgeManager
{
    public class NiteForgeManager : GenericPlugin
    {
        private static readonly ILogger Logger = LogManager.GetLogger();
        public const string PluginGuid = "9c4e7a21-5b8d-4f13-a8c2-7e3f19d04b6a";

        public NiteForgeManagerSettingsViewModel SettingsViewModel { get; }
        public CatalogService CatalogService { get; }
        public PackageInstallerService InstallerService { get; }

        private NiteForgeManagerView sidebarView;

        public override Guid Id { get; } = Guid.Parse(PluginGuid);

        public NiteForgeManager(IPlayniteAPI api) : base(api)
        {
            SettingsViewModel = new NiteForgeManagerSettingsViewModel(this);
            CatalogService = new CatalogService(api.Paths.ConfigurationPath, GetPluginUserDataPath());
            InstallerService = new PackageInstallerService();

            Properties = new GenericPluginProperties
            {
                HasSettings = true
            };
        }

        public override void OnApplicationStarted(OnApplicationStartedEventArgs args)
        {
            if (SettingsViewModel.Settings.CheckUpdatesOnStartup)
            {
                Task.Run(async () => await CheckForUpdatesInBackgroundAsync());
            }
        }

        private async Task CheckForUpdatesInBackgroundAsync()
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(4)).ConfigureAwait(false);
                var manifest = await CatalogService.FetchCatalogAsync(SettingsViewModel.Settings.FeedUrl).ConfigureAwait(false);
                var installed = CatalogService.ScanInstalledAddons();
                var items = CatalogService.BuildDisplayItems(manifest, installed, SettingsViewModel.Settings.IncludePenumbraThemes);
                var updates = items.Where(i => i.IsUpdateAvailable).ToList();

                if (updates.Count > 0 && SettingsViewModel.Settings.ShowUpdateNotifications)
                {
                    var names = string.Join(", ", updates.Take(3).Select(u => u.Name));
                    if (updates.Count > 3)
                    {
                        names += $" (+{updates.Count - 3})";
                    }

                    Logger.Info($"NiteForge Manager: {updates.Count} update(s) available ({names}).");
                    var msg = $"NiteForge: {updates.Count} update{(updates.Count == 1 ? "" : "s")} available ({names}). Open NiteForge Manager in the sidebar to update.";

                    Application.Current?.Dispatcher?.BeginInvoke(new Action(() =>
                    {
                        try
                        {
                            PlayniteApi.Notifications.Add(new NotificationMessage(
                                "niteforge-updates-available",
                                msg,
                                NotificationType.Info,
                                () => OpenManagerWindowFallback()));
                        }
                        catch (Exception uiEx)
                        {
                            Logger.Warn(uiEx, "NiteForge Manager: failed to post update notification.");
                        }
                    }));
                }
                else
                {
                    Logger.Info($"NiteForge Manager: startup check complete ({items.Count} catalog items, 0 updates).");
                }
            }
            catch (Exception ex)
            {
                Logger.Warn(ex, "NiteForge Manager: background update check failed.");
            }
        }

        private void OpenManagerWindowFallback()
        {
            Application.Current?.Dispatcher?.Invoke(() =>
            {
                var window = PlayniteApi.Dialogs.CreateWindow(new WindowCreationOptions
                {
                    ShowMinimizeButton = false,
                    ShowMaximizeButton = true,
                    ShowCloseButton = true
                });
                window.Title = "NiteForge Manager";
                window.Width = 1020;
                window.Height = 720;
                window.Owner = PlayniteApi.Dialogs.GetCurrentAppWindow();
                window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                var view = new NiteForgeManagerView(this);
                window.Content = view;
                window.ShowDialog();
            });
        }

        public override IEnumerable<SidebarItem> GetSidebarItems()
        {
            var iconPath = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? string.Empty, "icon.png");
            object iconObj = null;
            if (File.Exists(iconPath))
            {
                try
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.UriSource = new Uri(iconPath, UriKind.Absolute);
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();
                    bmp.Freeze();
                    iconObj = new Image
                    {
                        Source = bmp,
                        Width = 22,
                        Height = 22
                    };
                }
                catch { }
            }

            yield return new SidebarItem
            {
                Title = "NiteForge Manager",
                Type = SiderbarItemType.View,
                Icon = iconObj,
                Opened = () =>
                {
                    if (sidebarView == null)
                    {
                        sidebarView = new NiteForgeManagerView(this);
                    }
                    else
                    {
                        _ = sidebarView.RefreshCatalogAsync();
                    }
                    return sidebarView;
                }
            };
        }

        public override IEnumerable<MainMenuItem> GetMainMenuItems(GetMainMenuItemsArgs args)
        {
            yield return new MainMenuItem
            {
                Description = ResourceProvider.GetString("LOC_NiteForge_MenuCheckUpdates") ?? "Open NiteForge Manager / Check Updates",
                MenuSection = "@NiteForge Manager",
                Action = _ => OpenManagerWindowFallback()
            };
        }

        public override ISettings GetSettings(bool firstRunSettings) => SettingsViewModel;

        public override UserControl GetSettingsView(bool firstRunSettings) => new NiteForgeManagerSettingsView();
    }
}
