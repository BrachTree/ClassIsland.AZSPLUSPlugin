using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Threading;
using ClassIsland.AZSPlusPlugin.Helpers;
using Microsoft.Extensions.Hosting;

namespace ClassIsland.AZSPlusPlugin.Services;

/// <summary>
/// 隐藏 ClassIsland 自带提醒遮罩的底色，让自带提醒直接显示内容；
/// 插件自己的生日强提醒不受影响（其遮罩会被单独接管颜色）。
/// </summary>
public sealed class MaskOverrideService : IHostedService
{
    private const int RescanIntervalTicks = 10;

    private readonly AzsPlusSettingsService _settingsService;
    private readonly DispatcherTimer _timer;
    private readonly List<Control> _knownMaskControls = new();
    private int _tickCount;

    /// <summary>
    /// 初始化遮罩接管服务。
    /// </summary>
    public MaskOverrideService(AzsPlusSettingsService settingsService)
    {
        _settingsService = settingsService;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _timer.Tick += (_, _) => Apply();
    }

    /// <summary>
    /// 启动定时接管。
    /// </summary>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        _timer.Start();
        return Task.CompletedTask;
    }

    /// <summary>
    /// 停止定时接管。
    /// </summary>
    public Task StopAsync(CancellationToken cancellationToken)
    {
        _timer.Stop();
        return Task.CompletedTask;
    }

    private void Apply()
    {
        try
        {
            if (_knownMaskControls.Count == 0 || _tickCount++ % RescanIntervalTicks == 0)
            {
                RefreshKnownMaskControls();
            }

            var hideBuiltInMask = _settingsService.Settings.HideBuiltInMask;
            var accentBrush = hideBuiltInMask ? null : MaskVisualHelper.FindAccentMaskBrush();

            foreach (var control in _knownMaskControls)
            {
                if (MaskFillClaims.IsClaimed(control))
                {
                    continue;
                }

                if (!ReferenceEquals(MaskVisualHelper.GetFill(control), accentBrush))
                {
                    MaskVisualHelper.SetFill(control, accentBrush);
                }
            }
        }
        catch
        {
            // 遮罩接管属于辅助效果，任何异常都不应影响提醒功能。
        }
    }

    private void RefreshKnownMaskControls()
    {
        _knownMaskControls.Clear();
        var application = Application.Current;
        if (application?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
        {
            return;
        }

        foreach (var window in desktop.Windows)
        {
            foreach (var control in MaskVisualHelper.FindMaskBackgroundControls(window))
            {
                if (!_knownMaskControls.Contains(control))
                {
                    _knownMaskControls.Add(control);
                }
            }
        }
    }
}
