using System;
using System.ComponentModel;
using System.Linq;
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
    /// 已选择的提前提醒天数的描述。
    /// </summary>
    public string AdvanceDaysSummary => Settings.EnabledAdvanceDays.Count == 0
        ? "还没有选择提醒天数，目前不会发出任何生日提醒。"
        : $"将在生日前 {string.Join("、", Settings.EnabledAdvanceDays.Select(x => $"{x} 天"))} 提醒。";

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
                OnPropertyChanged(nameof(AdvanceDaysSummary));
                break;
            case nameof(AzsPlusSettings.TimingMode):
                OnPropertyChanged(nameof(IsAfterSchoolMode));
                OnPropertyChanged(nameof(IsCustomTimeMode));
                OnPropertyChanged(nameof(IsCustomTimeEnabled));
                break;
            default:
                break;
        }
    }
}
