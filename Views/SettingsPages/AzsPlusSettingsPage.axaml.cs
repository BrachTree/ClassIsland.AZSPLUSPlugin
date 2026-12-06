using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using ClassIsland.AZSPlusPlugin.Services;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Shared;
using ClassIsland.Core.Attributes;

namespace ClassIsland.AZSPlusPlugin.Views.SettingsPages;

/// <summary>
/// AZS.Plus 插件设置页面，包含生日强提醒相关设置。
/// </summary>
[SettingsPageInfo("classisland.azsplus", "AZS.Plus", "\uEF27", "\uEF26")]
public partial class AzsPlusSettingsPage : SettingsPageBase
{
    private readonly AzsPlusSettingsService _settingsService;
    private readonly BirthdayReminderService _reminderService;

    /// <summary>
    /// 供 XAML 加载器使用的无参构造函数。
    /// </summary>
    public AzsPlusSettingsPage()
        : this(IAppHost.GetService<AzsPlusSettingsService>(), IAppHost.GetService<BirthdayReminderService>())
    {
    }

    /// <summary>
    /// 初始化 AZS.Plus 设置页面。
    /// </summary>
    public AzsPlusSettingsPage(AzsPlusSettingsService settingsService, BirthdayReminderService reminderService)
    {
        _settingsService = settingsService;
        _reminderService = reminderService;

        InitializeComponent();
        DataContext = new AzsPlusSettingsPageViewModel(settingsService, reminderService);
    }

    private AzsPlusSettingsPageViewModel? ViewModel => DataContext as AzsPlusSettingsPageViewModel;

    private async void ButtonBrowseFile_OnClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel == null)
            {
                return;
            }

            var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "选择生日表格文件",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("表格文件")
                    {
                        Patterns = new[] { "*.xlsx", "*.csv", "*.txt", "*.tsv" },
                        MimeTypes = new[] { "text/plain", "text/csv" }
                    },
                    new FilePickerFileType("所有文件")
                    {
                        Patterns = new[] { "*.*" },
                        MimeTypes = new[] { "*/*" }
                    }
                }
            });

            if (files.Count == 0)
            {
                return;
            }

            var file = files[0];
            var path = file.TryGetLocalPath() ?? file.Path.LocalPath;
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            _settingsService.Settings.BirthdayFilePath = path;
            _reminderService.RefreshFile();
            ViewModel?.RefreshFileStatus();
        }
        catch
        {
            // 用户取消或选择文件失败时忽略。
        }
    }

    private void ButtonRefreshFile_OnClick(object? sender, RoutedEventArgs e)
    {
        _reminderService.RefreshFile();
        ViewModel?.RefreshFileStatus();
    }

    private void ButtonTestReminder_OnClick(object? sender, RoutedEventArgs e)
    {
        _reminderService.RequestTestReminder();
    }
}
