using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClassIsland.AZSPlusPlugin.Models;

/// <summary>
/// 生日强提醒的提醒时机。
/// </summary>
public enum BirthdayReminderTiming
{
    /// <summary>
    /// 在当天的课程结束后提醒。
    /// </summary>
    AfterSchool,

    /// <summary>
    /// 在指定的时间提醒。
    /// </summary>
    CustomTime
}

/// <summary>
/// 生日强提醒遮罩的配色方案。
/// </summary>
public enum MaskColorPreset
{
    /// <summary>
    /// 奶油蛋糕（淡黄色）。
    /// </summary>
    CreamCake,

    /// <summary>
    /// 草莓粉。
    /// </summary>
    Strawberry,

    /// <summary>
    /// 巧克力棕。
    /// </summary>
    Chocolate,

    /// <summary>
    /// 奶油渐变（多色混合）。
    /// </summary>
    CreamGradient
}

/// <summary>
/// AZS.Plus 插件的全局设置。
/// </summary>
public class AzsPlusSettings : ObservableObject
{
    /// <summary>
    /// 遮罩文字的默认值。
    /// </summary>
    public const string DefaultMaskText = "生日提醒";

    /// <summary>
    /// 遮罩内容的默认模板。
    /// </summary>
    public const string DefaultMaskContentTemplate = "{days}是{names}的生日（{date}），别忘了哦";

    /// <summary>
    /// 生日当天遮罩文字的默认值。
    /// </summary>
    public const string DefaultBirthdayDayMaskText = "生日快乐！";

    /// <summary>
    /// 生日当天遮罩内容的默认模板。
    /// </summary>
    public const string DefaultBirthdayDayContentTemplate = "今天是{names}的生日，生日快乐！";

    private bool _birthdayReminderEnabled;
    private bool _remind7DaysBefore;
    private bool _remind3DaysBefore;
    private bool _remind1DayBefore = true;
    private bool _remindOnBirthday = true;
    private string _birthdayFilePath = "";
    private BirthdayReminderTiming _timingMode = BirthdayReminderTiming.AfterSchool;
    private int _customReminderMinutes = 12 * 60;
    private int _maskDurationSeconds = 10;
    private int _contentDurationSeconds = 30;
    private MaskColorPreset _colorPreset = MaskColorPreset.CreamGradient;
    private bool _hideBuiltInMask = true;
    private string _maskText = DefaultMaskText;
    private string _maskContentTemplate = DefaultMaskContentTemplate;
    private string _birthdayDayMaskText = DefaultBirthdayDayMaskText;
    private string _birthdayDayContentTemplate = DefaultBirthdayDayContentTemplate;
    private string _lastNotifiedDate = "";

    /// <summary>
    /// 是否启用生日强提醒。默认关闭。
    /// </summary>
    public bool BirthdayReminderEnabled
    {
        get => _birthdayReminderEnabled;
        set => SetProperty(ref _birthdayReminderEnabled, value);
    }

    /// <summary>
    /// 是否在生日前 7 天提醒。
    /// </summary>
    public bool Remind7DaysBefore
    {
        get => _remind7DaysBefore;
        set => SetProperty(ref _remind7DaysBefore, value);
    }

    /// <summary>
    /// 是否在生日前 3 天提醒。
    /// </summary>
    public bool Remind3DaysBefore
    {
        get => _remind3DaysBefore;
        set => SetProperty(ref _remind3DaysBefore, value);
    }

    /// <summary>
    /// 是否在生日前 1 天提醒。
    /// </summary>
    public bool Remind1DayBefore
    {
        get => _remind1DayBefore;
        set => SetProperty(ref _remind1DayBefore, value);
    }

    /// <summary>
    /// 是否在生日当天提醒。
    /// </summary>
    public bool RemindOnBirthday
    {
        get => _remindOnBirthday;
        set => SetProperty(ref _remindOnBirthday, value);
    }

    /// <summary>
    /// 生日表格文件路径。与「生日显示」组件使用相同的文件格式。
    /// </summary>
    public string BirthdayFilePath
    {
        get => _birthdayFilePath;
        set => SetProperty(ref _birthdayFilePath, value);
    }

    /// <summary>
    /// 提醒时机。
    /// </summary>
    public BirthdayReminderTiming TimingMode
    {
        get => _timingMode;
        set => SetProperty(ref _timingMode, value);
    }

    /// <summary>
    /// 指定提醒时间（以当天 0 点起的分钟数保存）。
    /// </summary>
    public int CustomReminderMinutes
    {
        get => _customReminderMinutes;
        set
        {
            if (SetProperty(ref _customReminderMinutes, Math.Clamp(value, 0, 23 * 60 + 59)))
            {
                OnPropertyChanged(nameof(CustomReminderTime));
            }
        }
    }

    /// <summary>
    /// 强提醒遮罩的显示时长（秒）。
    /// </summary>
    public int MaskDurationSeconds
    {
        get => _maskDurationSeconds;
        set => SetProperty(ref _maskDurationSeconds, Math.Clamp(value, 3, 60));
    }

    /// <summary>
    /// 强提醒内容（遮罩下方文字）的显示时长（秒）。
    /// </summary>
    public int ContentDurationSeconds
    {
        get => _contentDurationSeconds;
        set => SetProperty(ref _contentDurationSeconds, Math.Clamp(value, 5, 120));
    }

    /// <summary>
    /// 遮罩配色方案。
    /// </summary>
    public MaskColorPreset ColorPreset
    {
        get => _colorPreset;
        set => SetProperty(ref _colorPreset, value);
    }

    /// <summary>
    /// 是否隐藏 ClassIsland 自带的提醒遮罩底色，只保留插件遮罩（自带提醒则直接显示文字内容）。
    /// </summary>
    public bool HideBuiltInMask
    {
        get => _hideBuiltInMask;
        set => SetProperty(ref _hideBuiltInMask, value);
    }

    /// <summary>
    /// 强提醒遮罩上显示的文字。
    /// </summary>
    public string MaskText
    {
        get => _maskText;
        set => SetProperty(ref _maskText, value);
    }

    /// <summary>
    /// 强提醒遮罩内容的模板，支持 {days}、{names}、{date}、{count} 占位符。
    /// </summary>
    public string MaskContentTemplate
    {
        get => _maskContentTemplate;
        set => SetProperty(ref _maskContentTemplate, value);
    }

    /// <summary>
    /// 生日当天强提醒遮罩上显示的文字。
    /// </summary>
    public string BirthdayDayMaskText
    {
        get => _birthdayDayMaskText;
        set => SetProperty(ref _birthdayDayMaskText, value);
    }

    /// <summary>
    /// 生日当天强提醒遮罩内容的模板，支持 {days}、{names}、{date}、{count} 占位符。
    /// </summary>
    public string BirthdayDayContentTemplate
    {
        get => _birthdayDayContentTemplate;
        set => SetProperty(ref _birthdayDayContentTemplate, value);
    }

    /// <summary>
    /// 上次发送生日提醒的日期（yyyy-MM-dd），用于避免同一天重复提醒。
    /// </summary>
    public string LastNotifiedDate
    {
        get => _lastNotifiedDate;
        set => SetProperty(ref _lastNotifiedDate, value);
    }

    /// <summary>
    /// 指定提醒时间。
    /// </summary>
    [JsonIgnore]
    public TimeSpan CustomReminderTime
    {
        get => TimeSpan.FromMinutes(CustomReminderMinutes);
        set => CustomReminderMinutes = (int)(value.TotalMinutes + 0.5);
    }

    /// <summary>
    /// 获取已选择的提醒天数（0 表示生日当天）。
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<int> EnabledAdvanceDays
    {
        get
        {
            var days = new List<int>();
            if (RemindOnBirthday)
            {
                days.Add(0);
            }

            if (Remind7DaysBefore)
            {
                days.Add(7);
            }

            if (Remind3DaysBefore)
            {
                days.Add(3);
            }

            if (Remind1DayBefore)
            {
                days.Add(1);
            }

            return days;
        }
    }

    /// <summary>
    /// 当任意提醒天数选项被修改时，通知 <see cref="EnabledAdvanceDays"/> 变化。
    /// </summary>
    public void NotifyAdvanceDaysChanged()
    {
        OnPropertyChanged(nameof(EnabledAdvanceDays));
    }

    /// <summary>
    /// 已启用的提醒天数是否为非空。
    /// </summary>
    [JsonIgnore]
    public bool HasEnabledAdvanceDays => EnabledAdvanceDays.Count > 0;

    /// <summary>
    /// 检查是否有任何提醒天数被选中。
    /// </summary>
    public bool ValidateAdvanceDays()
    {
        return EnabledAdvanceDays.Count > 0;
    }

    /// <summary>
    /// 已选天数的可读描述，例如「当天、7 天、1 天」。
    /// </summary>
    public string GetEnabledAdvanceDaysText()
    {
        var days = EnabledAdvanceDays;
        return days.Count == 0 ? "未选择" : string.Join("、", days.Select(FormatDay));
    }

    private static string FormatDay(int days)
    {
        return days == 0 ? "当天" : $"{days} 天";
    }
}
