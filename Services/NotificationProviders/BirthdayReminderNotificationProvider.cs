using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Threading;
using ClassIsland.AZSPlusPlugin.Helpers;
using ClassIsland.AZSPlusPlugin.Models;
using ClassIsland.AZSPlusPlugin.Views;
using ClassIsland.Core.Abstractions.Services;
using ClassIsland.Core.Abstractions.Services.NotificationProviders;
using ClassIsland.Core.Attributes;
using NotificationContent = ClassIsland.Core.Models.Notification.NotificationContent;
using NotificationRequest = ClassIsland.Core.Models.Notification.NotificationRequest;
using NotificationSettings = ClassIsland.Shared.Models.Notification.NotificationSettings;

namespace ClassIsland.AZSPlusPlugin.Services.NotificationProviders;

/// <summary>
/// 生日强提醒：在生日前指定的天数（含生日当天）发出全屏遮罩提醒。
/// </summary>
[NotificationProviderInfo("A3D8F1C2-7B64-4E9A-9C15-6D2E8F0A5B73", "生日强提醒", "\ue8ac",
    "在生日当天以及生日前 7 天 / 3 天 / 1 天发出醒目提醒，提醒时机可设为当天课程结束后或指定时间。")]
public class BirthdayReminderNotificationProvider : NotificationProviderBase
{
    private readonly AzsPlusSettingsService _settingsService;
    private readonly BirthdayReminderService _reminderService;
    private readonly ILessonsService _lessonsService;
    private readonly IExactTimeService _exactTimeService;
    private readonly DispatcherTimer _timer;

    /// <summary>
    /// 初始化生日强提醒提供方。
    /// </summary>
    public BirthdayReminderNotificationProvider(
        AzsPlusSettingsService settingsService,
        BirthdayReminderService reminderService,
        ILessonsService lessonsService,
        IExactTimeService exactTimeService)
    {
        _settingsService = settingsService;
        _reminderService = reminderService;
        _lessonsService = lessonsService;
        _exactTimeService = exactTimeService;

        _reminderService.TestReminderRequested += OnTestReminderRequested;
        _lessonsService.OnAfterSchool += OnAfterSchool;

        // 提醒提供方在应用启动时被构造，无法 override StartAsync，因此在这里启动检查定时器。
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(15)
        };
        _timer.Tick += (_, _) => CheckReminder();
        _timer.Start();
    }

    private AzsPlusSettings Settings => _settingsService.Settings;

    private void OnTestReminderRequested(object? sender, EventArgs e)
    {
        try
        {
            var today = _exactTimeService.GetCurrentLocalDateTime().Date;
            var reminders = _reminderService.GetTodayReminders(today);
            if (reminders.Count == 0)
            {
                // 当天没有真实生日时，用一个「当天的示例」来预览生日当天的强提醒效果。
                reminders = new[]
                {
                    new BirthdayReminder(
                        new BirthdayEntry
                        {
                            Name = "测试同学",
                            Month = today.Month,
                            Day = today.Day
                        },
                        0,
                        today)
                };
            }

            ShowBirthdayNotification(reminders, true);
        }
        catch
        {
            // 测试提醒失败不影响插件运行。
        }
    }

    private void OnAfterSchool(object? sender, EventArgs e)
    {
        if (Settings.TimingMode != BirthdayReminderTiming.AfterSchool)
        {
            return;
        }

        CheckReminder();
    }

    private void CheckReminder()
    {
        try
        {
            if (!Settings.BirthdayReminderEnabled)
            {
                return;
            }

            var now = _exactTimeService.GetCurrentLocalDateTime();
            var todayText = now.ToString("yyyy-MM-dd");
            if (Settings.LastNotifiedDate == todayText)
            {
                return;
            }

            var reminderTime = _reminderService.GetReminderTimeOfDay();
            if (reminderTime == null || now.TimeOfDay < reminderTime.Value)
            {
                return;
            }

            var reminders = _reminderService.GetTodayReminders(now);
            if (reminders.Count == 0)
            {
                return;
            }

            ShowBirthdayNotification(reminders, false);
            Settings.LastNotifiedDate = todayText;
        }
        catch
        {
            // 定时检查中出现异常时忽略，等待下一次检查。
        }
    }

    private void ShowBirthdayNotification(IReadOnlyList<BirthdayReminder> reminders, bool isTest)
    {
        var maskDuration = TimeSpan.FromSeconds(Math.Clamp(Settings.MaskDurationSeconds, 3, 60));

        // 只有生日当天的提醒时（例如当天只有一个人过生日），使用生日专用的遮罩文字。
        var onlyBirthdayToday = reminders.All(x => x.DaysUntil <= 0);
        var maskText = onlyBirthdayToday
            ? ReminderTextFormatter.FormatMaskText(Settings.BirthdayDayMaskText, isTest,
                AzsPlusSettings.DefaultBirthdayDayMaskText)
            : ReminderTextFormatter.FormatMaskText(Settings.MaskText, isTest);
        var contentText = ReminderTextFormatter.FormatContent(Settings.MaskContentTemplate,
            Settings.BirthdayDayContentTemplate, reminders);

        // 遮罩颜色取自设置中的配色方案；Color 同时用于提醒的涟漪特效颜色。
        var backgroundBrush = MaskColorPalette.GetBackgroundBrush(Settings.ColorPreset);
        var textBrush = MaskColorPalette.GetTextBrush(Settings.ColorPreset);
        var maskContent = new NotificationContent(
            new BirthdayMaskContent(maskText, backgroundBrush, textBrush, () => Settings.HideBuiltInMask))
        {
            Color = backgroundBrush,
            Duration = maskDuration
        };
        var contentDuration =
            TimeSpan.FromSeconds(Math.Clamp(Settings.ContentDurationSeconds, 5, 120));
        var overlayContent = NotificationContent.CreateSimpleTextContent(
            contentText,
            content => content.Duration = contentDuration);

        ShowNotification(new NotificationRequest
        {
            MaskContent = maskContent,
            OverlayContent = overlayContent,
            RequestNotificationSettings = new NotificationSettings
            {
                IsSettingsEnabled = true,
                IsNotificationTopmostEnabled = true,
                IsNotificationEffectEnabled = true,
                IsNotificationSoundEnabled = false,
                IsSpeechEnabled = false
            }
        });
    }
}
