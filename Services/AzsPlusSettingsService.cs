using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClassIsland.AZSPlusPlugin.Models;

namespace ClassIsland.AZSPlusPlugin.Services;

/// <summary>
/// 负责 AZS.Plus 插件设置的读取与保存。
/// </summary>
public sealed class AzsPlusSettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly object _saveLock = new();
    private readonly string _filePath;
    private bool _suppressSave;

    /// <summary>
    /// 初始化设置服务，并从磁盘加载设置。
    /// </summary>
    /// <param name="filePath">设置文件的完整路径。</param>
    public AzsPlusSettingsService(string filePath)
    {
        _filePath = filePath;
        Settings = Load(filePath);
        Settings.PropertyChanged += (_, _) => Save();
    }

    /// <summary>
    /// 当前设置。
    /// </summary>
    public AzsPlusSettings Settings { get; }

    /// <summary>
    /// 设置文件路径。
    /// </summary>
    public string FilePath => _filePath;

    private AzsPlusSettings Load(string filePath)
    {
        try
        {
            if (File.Exists(filePath))
            {
                var json = File.ReadAllText(filePath);
                var settings = JsonSerializer.Deserialize<AzsPlusSettings>(json, JsonOptions);
                if (settings != null)
                {
                    // 旧版设置文件中没有「生日当天提醒」字段。升级到 1.1.2.0 后强提醒默认关闭，
                    // 这里也把旧设置视为关闭，避免用户升级后被意外弹出的全屏提醒打扰。
                    if (!json.Contains("\"RemindOnBirthday\"", StringComparison.Ordinal))
                    {
                        settings.BirthdayReminderEnabled = false;
                    }

                    if (string.IsNullOrWhiteSpace(settings.MaskText))
                    {
                        settings.MaskText = AzsPlusSettings.DefaultMaskText;
                    }

                    if (string.IsNullOrWhiteSpace(settings.MaskContentTemplate))
                    {
                        settings.MaskContentTemplate = AzsPlusSettings.DefaultMaskContentTemplate;
                    }

                    if (string.IsNullOrWhiteSpace(settings.BirthdayDayMaskText))
                    {
                        settings.BirthdayDayMaskText = AzsPlusSettings.DefaultBirthdayDayMaskText;
                    }

                    if (string.IsNullOrWhiteSpace(settings.BirthdayDayContentTemplate))
                    {
                        settings.BirthdayDayContentTemplate = AzsPlusSettings.DefaultBirthdayDayContentTemplate;
                    }

                    return settings;
                }
            }
        }
        catch
        {
            // 设置文件损坏时回退到默认设置，不阻塞插件加载。
        }

        return new AzsPlusSettings();
    }

    /// <summary>
    /// 将当前设置写入磁盘。
    /// </summary>
    public void Save()
    {
        if (_suppressSave)
        {
            return;
        }

        lock (_saveLock)
        {
            try
            {
                var directory = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var json = JsonSerializer.Serialize(Settings, JsonOptions);
                var tempPath = _filePath + ".tmp";
                File.WriteAllText(tempPath, json);
                File.Move(tempPath, _filePath, true);
            }
            catch
            {
                // 保存失败时忽略异常，避免影响用户操作。
            }
        }
    }

    /// <summary>
    /// 在不触发保存的情况下应用一批设置修改。
    /// </summary>
    public void UpdateSilently(Action<AzsPlusSettings> update)
    {
        _suppressSave = true;
        try
        {
            update(Settings);
        }
        finally
        {
            _suppressSave = false;
        }
    }
}
