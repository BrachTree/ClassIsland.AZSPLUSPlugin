using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Threading;
using ClassIsland.AZSPlusPlugin.Models;
using ClassIsland.Core.Abstractions.Services;
using ClassIsland.Core.Abstractions.Services.NotificationProviders;
using ClassIsland.Core.Attributes;
using NotificationContent = ClassIsland.Core.Models.Notification.NotificationContent;
using NotificationRequest = ClassIsland.Core.Models.Notification.NotificationRequest;
using NotificationSettings = ClassIsland.Shared.Models.Notification.NotificationSettings;

namespace ClassIsland.AZSPlusPlugin.Services.NotificationProviders;

/// <summary>
/// 生日强提醒：在生日前指定的天数发出全屏遮罩提醒。
/// </summary>
[NotificationProviderInfo("A3D8F1C2-7B64-4E9A-9C15-6D2E8F0A5B73", "生日强提醒", "\ue8ac",
    "在生日前 7 天 / 3 天 / 1 天发出醒目提醒，提醒时机可设为当天课程结束后或指定时间。")]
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
            var testReminder = new BirthdayReminder(
                new BirthdayEntry
                {
                    Name = "测试同学",
                    Month = today.Month,
                    Day = today.Day
                },
                3,
                today.AddDays(3));
            ShowBirthdayNotification(new[] { testReminder }, true);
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
        var maskContent = NotificationContent.CreateTwoIconsMask(
            isTest ? "生日提醒（测试）" : "生日提醒",
            rightIcon: "\ue8ac",
            factory: content => content.Duration = maskDuration);
        var overlayContent = NotificationContent.CreateSimpleTextContent(
            BuildOverlayText(reminders),
            content => content.Duration = TimeSpan.FromSeconds(30));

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

    private static string BuildOverlayText(IReadOnlyList<BirthdayReminder> reminders)
    {
        var lines = reminders.Select(reminder => reminder.DaysUntil switch
        {
            0 => $"今天是「{reminder.Entry.Name}」的生日（{reminder.BirthdayDate:M月d日}），别忘了送上祝福！",
            1 => $"明天是「{reminder.Entry.Name}」的生日（{reminder.BirthdayDate:M月d日}）。",
            _ => $"还有 {reminder.DaysUntil} 天是「{reminder.Entry.Name}」的生日（{reminder.BirthdayDate:M月d日}）。"
        });

        return string.Join("\n", lines) + "\n记得提前准备生日祝福哦！";
    }
}
