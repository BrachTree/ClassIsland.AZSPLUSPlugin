using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Avalonia.Media;
using ClassIsland.AZSPlusPlugin.Helpers;
using ClassIsland.AZSPlusPlugin.Models;
using ClassIsland.AZSPlusPlugin.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClassIsland.AZSPlusPlugin.Views.SettingsPages;

/// <summary>
/// AZS.Plus 设置页面的视图模型。
/// </summary>
public class AzsPlusSettingsPageViewModel : ObservableObject
{
    private readonly BirthdayReminderService _reminderService;

    /// <summary>
    /// 初始化视图模型。
    /// </summary>
    public AzsPlusSettingsPageViewModel(AzsPlusSettingsService settingsService, BirthdayReminderService reminderService)
    {
        _reminderService = reminderService;
        Settings = settingsService.Settings;
        Settings.PropertyChanged += OnSettingsPropertyChanged;
    }

    /// <summary>
    /// 当前设置。
    /// </summary>
    public AzsPlusSettings Settings { get; }

    /// <summary>
    /// 生日表格文件的加载状态。
    /// </summary>
    public string FileStatusText => _reminderService.GetFileStatusText();

    /// <summary>
    /// 已选择的提醒天数的描述。
    /// </summary>
    public string AdvanceDaysSummary => Settings.EnabledAdvanceDays.Count == 0
        ? "还没有选择任何提醒时间点，目前不会发出生日提醒。"
        : $"将在 {string.Join("、", Settings.EnabledAdvanceDays.Select(x => x == 0 ? "生日当天" : $"生日前 {x} 天"))} 提醒。";

    /// <summary>
    /// 遮罩内容的预览文字（使用第一条示例生日）。
    /// </summary>
    public string MaskContentPreview
    {
        get
        {
            var sample = new[]
            {
                new BirthdayReminder(
                    new BirthdayEntry { Name = "张三", Month = 3, Day = 8 },
                    3,
                    DateTime.Today.AddDays(3))
            };
            return ReminderTextFormatter.FormatContent(Settings.MaskContentTemplate, sample);
        }
    }

    /// <summary>
    /// 生日当天遮罩内容的预览文字（使用示例生日）。
    /// </summary>
    public string BirthdayDayContentPreview
    {
        get
        {
            var sample = new[]
            {
                new BirthdayReminder(
                    new BirthdayEntry { Name = "张三", Month = 3, Day = 8 },
                    0,
                    DateTime.Today)
            };
            return ReminderTextFormatter.FormatContent(Settings.MaskContentTemplate,
                Settings.BirthdayDayContentTemplate, sample);
        }
    }

    /// <summary>
    /// 「当天课程结束后」选项是否被选中。
    /// </summary>
    public bool? IsAfterSchoolMode
    {
        get => Settings.TimingMode == BirthdayReminderTiming.AfterSchool;
        set
        {
            if (value == true)
            {
                Settings.TimingMode = BirthdayReminderTiming.AfterSchool;
            }
        }
    }

    /// <summary>
    /// 「指定时间」选项是否被选中。
    /// </summary>
    public bool? IsCustomTimeMode
    {
        get => Settings.TimingMode == BirthdayReminderTiming.CustomTime;
        set
        {
            if (value == true)
            {
                Settings.TimingMode = BirthdayReminderTiming.CustomTime;
            }
        }
    }

    /// <summary>
    /// 指定时间选择器是否可用。
    /// </summary>
    public bool IsCustomTimeEnabled => Settings.TimingMode == BirthdayReminderTiming.CustomTime;

    /// <summary>
    /// 指定的提醒时间。
    /// </summary>
    public TimeSpan? CustomTimeValue
    {
        get => Settings.CustomReminderTime;
        set
        {
            if (value is { } time)
            {
                Settings.CustomReminderTime = TimeSpan.FromMinutes(Math.Round(time.TotalMinutes));
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// 强提醒遮罩的显示时长（秒）。
    /// </summary>
    public decimal? MaskDurationValue
    {
        get => Settings.MaskDurationSeconds;
        set
        {
            if (value is { } duration)
            {
                Settings.MaskDurationSeconds = (int)Math.Round(duration);
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// 强提醒内容（遮罩下方文字）的显示时长（秒）。
    /// </summary>
    public decimal? ContentDurationValue
    {
        get => Settings.ContentDurationSeconds;
        set
        {
            if (value is { } duration)
            {
                Settings.ContentDurationSeconds = (int)Math.Round(duration);
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// 可选的遮罩配色方案名称。
    /// </summary>
    public IReadOnlyList<string> ColorPresetOptions => MaskColorPalette.GetNames();

    /// <summary>
    /// 当前选中的遮罩配色方案下标。
    /// </summary>
    public int SelectedColorPresetIndex
    {
        get => Math.Clamp((int)Settings.ColorPreset, 0, ColorPresetOptions.Count - 1);
        set
        {
            if (value >= 0 && value < ColorPresetOptions.Count && Settings.ColorPreset != (MaskColorPreset)value)
            {
                Settings.ColorPreset = (MaskColorPreset)value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// 当前配色方案的预览画刷。
    /// </summary>
    public IBrush MaskColorPreview => MaskColorPalette.GetBackgroundBrush(Settings.ColorPreset);

    /// <summary>
    /// 刷新生日表格文件的加载状态。
    /// </summary>
    public void RefreshFileStatus()
    {
        OnPropertyChanged(nameof(FileStatusText));
    }

    private void OnSettingsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(AzsPlusSettings.BirthdayFilePath):
                OnPropertyChanged(nameof(FileStatusText));
                break;
            case nameof(AzsPlusSettings.Remind7DaysBefore):
            case nameof(AzsPlusSettings.Remind3DaysBefore):
            case nameof(AzsPlusSettings.Remind1DayBefore):
            case nameof(AzsPlusSettings.RemindOnBirthday):
                OnPropertyChanged(nameof(AdvanceDaysSummary));
                break;
            case nameof(AzsPlusSettings.MaskContentTemplate):
                OnPropertyChanged(nameof(MaskContentPreview));
                OnPropertyChanged(nameof(BirthdayDayContentPreview));
                break;
            case nameof(AzsPlusSettings.BirthdayDayContentTemplate):
                OnPropertyChanged(nameof(BirthdayDayContentPreview));
                break;
            case nameof(AzsPlusSettings.TimingMode):
                OnPropertyChanged(nameof(IsAfterSchoolMode));
                OnPropertyChanged(nameof(IsCustomTimeMode));
                OnPropertyChanged(nameof(IsCustomTimeEnabled));
                break;
            case nameof(AzsPlusSettings.ColorPreset):
                OnPropertyChanged(nameof(SelectedColorPresetIndex));
                OnPropertyChanged(nameof(MaskColorPreview));
                break;
            default:
                break;
        }
    }
}
