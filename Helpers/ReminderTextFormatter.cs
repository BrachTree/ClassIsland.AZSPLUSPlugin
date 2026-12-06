using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ClassIsland.AZSPlusPlugin.Models;
using ClassIsland.AZSPlusPlugin.Services;

namespace ClassIsland.AZSPlusPlugin.Helpers;

/// <summary>
/// 生日强提醒文字格式化工具：把用户自定义的模板替换为实际提醒内容。
/// </summary>
public static class ReminderTextFormatter
{
    private static readonly Regex TokenRegex = new(@"\{(?<token>days|names|date|count)\}",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// 格式化遮罩文字。
    /// </summary>
    /// <param name="text">用户自定义的遮罩文字，为空时使用默认值。</param>
    /// <param name="isTest">是否为测试提醒。</param>
    /// <param name="fallback">自定义文字为空时使用的默认值。</param>
    public static string FormatMaskText(string? text, bool isTest,
        string fallback = AzsPlusSettings.DefaultMaskText)
    {
        var maskText = string.IsNullOrWhiteSpace(text) ? fallback : text.Trim();
        return isTest ? $"{maskText}（测试）" : maskText;
    }

    /// <summary>
    /// 格式化遮罩内容。同一天数的生日会合并成一行，并使用模板替换占位符。
    /// </summary>
    /// <param name="template">用户自定义的模板，为空时使用默认模板。</param>
    /// <param name="reminders">需要提醒的生日列表。</param>
    public static string FormatContent(string? template, IReadOnlyList<BirthdayReminder> reminders)
    {
        return FormatContent(template, null, reminders);
    }

    /// <summary>
    /// 格式化遮罩内容。生日当天的内容使用单独的模板。
    /// </summary>
    /// <param name="template">提前提醒使用的模板，为空时使用默认模板。</param>
    /// <param name="birthdayDayTemplate">生日当天使用的模板，为空时使用默认模板。</param>
    /// <param name="reminders">需要提醒的生日列表。</param>
    public static string FormatContent(string? template, string? birthdayDayTemplate,
        IReadOnlyList<BirthdayReminder> reminders)
    {
        if (reminders.Count == 0)
        {
            return "";
        }

        var contentTemplate = string.IsNullOrWhiteSpace(template)
            ? AzsPlusSettings.DefaultMaskContentTemplate
            : template;
        var birthdayDayContentTemplate = string.IsNullOrWhiteSpace(birthdayDayTemplate)
            ? AzsPlusSettings.DefaultBirthdayDayContentTemplate
            : birthdayDayTemplate;

        var lines = new List<string>();
        foreach (var group in reminders.GroupBy(x => x.DaysUntil).OrderBy(x => x.Key))
        {
            var names = string.Join(" ",
                group.Select(x => x.Entry.Name?.Trim()).Where(x => !string.IsNullOrEmpty(x)));
            var date = group.First().BirthdayDate;
            var count = group.Count();
            var groupTemplate = group.Key <= 0 ? birthdayDayContentTemplate : contentTemplate;
            lines.Add(TokenRegex.Replace(groupTemplate, match =>
            {
                var token = match.Groups["token"].Value.ToLowerInvariant();
                return token switch
                {
                    "days" => FormatDays(group.Key),
                    "names" => names,
                    "date" => date.ToString("M月d日"),
                    "count" => count.ToString(),
                    _ => match.Value
                };
            }));
        }

        return string.Join("\n", lines);
    }

    /// <summary>
    /// 把剩余天数格式化为「今天」「明天」「N天后」。
    /// </summary>
    public static string FormatDays(int daysUntil)
    {
        return daysUntil switch
        {
            <= 0 => "今天",
            1 => "明天",
            _ => $"{daysUntil}天后"
        };
    }
}
