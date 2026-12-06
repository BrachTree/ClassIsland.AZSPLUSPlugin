using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ClassIsland.AZSPlusPlugin.Helpers;
using ClassIsland.AZSPlusPlugin.Models;
using ClassIsland.Core.Abstractions.Services;

namespace ClassIsland.AZSPlusPlugin.Services;

/// <summary>
/// 一条生日提醒。
/// </summary>
/// <param name="Entry">对应的生日条目。</param>
/// <param name="DaysUntil">距生日还有多少天。</param>
/// <param name="BirthdayDate">下一次生日的日期。</param>
public sealed record BirthdayReminder(BirthdayEntry Entry, int DaysUntil, DateTime BirthdayDate);

/// <summary>
/// 负责加载生日表格、计算生日提醒并提供提醒时机。
/// </summary>
public sealed class BirthdayReminderService
{
    private readonly AzsPlusSettingsService _settingsService;
    private readonly ILessonsService _lessonsService;
    private readonly object _cacheLock = new();

    private string _cachedPath = "";
    private DateTime _cachedWriteTimeUtc = DateTime.MinValue;
    private long _cachedLength = -1;
    private List<BirthdayEntry> _cachedEntries = new();
    private string _cachedStatus = "未选择生日表格文件";

    /// <summary>
    /// 初始化生日提醒服务。
    /// </summary>
    public BirthdayReminderService(AzsPlusSettingsService settingsService, ILessonsService lessonsService)
    {
        _settingsService = settingsService;
        _lessonsService = lessonsService;
    }

    /// <summary>
    /// 在设置页请求发送一条测试提醒时触发。
    /// </summary>
    public event EventHandler? TestReminderRequested;

    /// <summary>
    /// 当前设置。
    /// </summary>
    public AzsPlusSettings Settings => _settingsService.Settings;

    /// <summary>
    /// 请求发送一条测试提醒。
    /// </summary>
    public void RequestTestReminder()
    {
        TestReminderRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// 获取生日表格中解析出的全部生日条目。
    /// </summary>
    public IReadOnlyList<BirthdayEntry> GetEntries()
    {
        EnsureCache();
        lock (_cacheLock)
        {
            return _cachedEntries;
        }
    }

    /// <summary>
    /// 强制重新读取生日表格文件。
    /// </summary>
    public void RefreshFile()
    {
        lock (_cacheLock)
        {
            _cachedPath = "";
            _cachedWriteTimeUtc = DateTime.MinValue;
            _cachedLength = -1;
        }

        EnsureCache();
    }

    /// <summary>
    /// 获取生日表格的加载状态描述。
    /// </summary>
    public string GetFileStatusText()
    {
        EnsureCache();
        lock (_cacheLock)
        {
            return _cachedStatus;
        }
    }

    /// <summary>
    /// 获取在指定日期需要提醒的生日。
    /// </summary>
    /// <param name="now">当前时间。</param>
    public IReadOnlyList<BirthdayReminder> GetTodayReminders(DateTime now)
    {
        var advanceDays = Settings.EnabledAdvanceDays;
        if (advanceDays.Count == 0)
        {
            return Array.Empty<BirthdayReminder>();
        }

        var today = now.Date;
        var result = new List<BirthdayReminder>();
        foreach (var entry in GetEntries())
        {
            var birthdayDate = ResolveBirthdayDate(entry, today);
            if (birthdayDate == null)
            {
                continue;
            }

            var daysUntil = (birthdayDate.Value - today).Days;
            if (advanceDays.Contains(daysUntil))
            {
                result.Add(new BirthdayReminder(entry, daysUntil, birthdayDate.Value));
            }
        }

        return result
            .OrderBy(x => x.DaysUntil)
            .ThenBy(x => x.Entry.Name, StringComparer.CurrentCulture)
            .ToList();
    }

    /// <summary>
    /// 获取当天的提醒时机。返回 <see langword="null"/> 表示当天不提醒。
    /// </summary>
    /// <remarks>
    /// 选择「当天课程结束后」时优先使用当天最后一节课的结束时间；如果当天没有课程安排
    /// （例如周末、假期，或课程表尚未加载），则退回到设置中的指定时间，保证当天仍然能收到提醒。
    /// </remarks>
    public TimeSpan? GetReminderTimeOfDay()
    {
        if (Settings.TimingMode == BirthdayReminderTiming.CustomTime)
        {
            return Settings.CustomReminderTime;
        }

        try
        {
            if (_lessonsService.IsClassPlanEnabled && _lessonsService.IsClassPlanLoaded)
            {
                var afterSchoolTime = _lessonsService.CurrentClassPlan?.ValidTimeLayoutItems
                    .LastOrDefault(x => x.TimeType is 0 or 1)?.EndTime;
                if (afterSchoolTime is { } endTime)
                {
                    return endTime;
                }
            }
        }
        catch
        {
            // 课程表读取失败时回退到指定时间。
        }

        return Settings.CustomReminderTime;
    }

    /// <summary>
    /// 获取下一次生日的日期（当天生日返回今天）。
    /// </summary>
    public static DateTime? ResolveBirthdayDate(BirthdayEntry entry, DateTime today)
    {
        if (entry.Month is < 1 or > 12 || entry.Day is < 1 or > 31)
        {
            return null;
        }

        var date = today.Date;
        for (var year = date.Year; year <= date.Year + 1; year++)
        {
            var daysInMonth = DateTime.DaysInMonth(year, entry.Month);
            var day = entry.Day;
            if (day > daysInMonth)
            {
                // 平年 2 月 29 日生日按 2 月 28 日处理，避免永远无法提醒。
                if (entry.Month == 2 && entry.Day == 29 && daysInMonth == 28)
                {
                    day = 28;
                }
                else
                {
                    return null;
                }
            }

            var candidate = new DateTime(year, entry.Month, day);
            if (candidate >= date)
            {
                return candidate;
            }
        }

        return null;
    }

    private void EnsureCache()
    {
        lock (_cacheLock)
        {
            var path = Settings.BirthdayFilePath;
            if (string.IsNullOrWhiteSpace(path))
            {
                ResetCache("未选择生日表格文件");
                return;
            }

            FileInfo fileInfo;
            try
            {
                fileInfo = new FileInfo(path);
                if (!fileInfo.Exists)
                {
                    ResetCache($"文件不存在：{path}");
                    return;
                }
            }
            catch (Exception ex)
            {
                ResetCache($"无法读取文件信息：{ex.Message}");
                return;
            }

            if (path == _cachedPath &&
                fileInfo.LastWriteTimeUtc == _cachedWriteTimeUtc &&
                fileInfo.Length == _cachedLength)
            {
                return;
            }

            try
            {
                var entries = BirthdayFileParser.Parse(path);
                _cachedPath = path;
                _cachedWriteTimeUtc = fileInfo.LastWriteTimeUtc;
                _cachedLength = fileInfo.Length;
                _cachedEntries = entries;
                _cachedStatus = entries.Count == 0
                    ? "已读取表格，但没有解析到有效的生日条目（请检查「姓名」「生日」两列）"
                    : $"已加载 {entries.Count} 条生日";
            }
            catch (Exception ex)
            {
                ResetCache($"加载失败：{ex.Message}");
            }
        }
    }

    private void ResetCache(string status)
    {
        _cachedPath = "";
        _cachedWriteTimeUtc = DateTime.MinValue;
        _cachedLength = -1;
        _cachedEntries = new List<BirthdayEntry>();
        _cachedStatus = status;
    }
}
