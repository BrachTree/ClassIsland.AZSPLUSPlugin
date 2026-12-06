using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using ClassIsland.AZSPlusPlugin.Models;

namespace ClassIsland.AZSPlusPlugin.Helpers;

/// <summary>
/// 遮罩配色方案对应的画刷。
/// </summary>
public static class MaskColorPalette
{
    /// <summary>
    /// 全部配色方案（按设置页展示顺序排列）。
    /// </summary>
    public static IReadOnlyList<MaskColorPreset> All { get; } = new[]
    {
        MaskColorPreset.CreamCake,
        MaskColorPreset.Strawberry,
        MaskColorPreset.Chocolate,
        MaskColorPreset.CreamGradient
    };

    private static readonly SolidColorBrush CreamCakeBackground = new(Color.Parse("#FFE3A3"));
    private static readonly SolidColorBrush CreamCakeText = new(Color.Parse("#6B4423"));
    private static readonly SolidColorBrush StrawberryBackground = new(Color.Parse("#FFC6D9"));
    private static readonly SolidColorBrush StrawberryText = new(Color.Parse("#7A2B45"));
    private static readonly SolidColorBrush ChocolateBackground = new(Color.Parse("#B57A45"));
    private static readonly SolidColorBrush ChocolateText = new(Color.Parse("#FFF4E6"));

    private static readonly LinearGradientBrush CreamGradientBackground = new()
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
        GradientStops =
        {
            new GradientStop(Color.Parse("#FFF3C8"), 0),
            new GradientStop(Color.Parse("#FFD9A0"), 0.35),
            new GradientStop(Color.Parse("#FFC2D8"), 0.7),
            new GradientStop(Color.Parse("#FFB3C7"), 1)
        }
    };

    private static readonly SolidColorBrush CreamGradientText = new(Color.Parse("#6B4423"));

    /// <summary>
    /// 获取配色方案的显示名称。
    /// </summary>
    public static string GetName(MaskColorPreset preset)
    {
        return preset switch
        {
            MaskColorPreset.CreamCake => "奶油蛋糕（淡黄）",
            MaskColorPreset.Strawberry => "草莓粉",
            MaskColorPreset.Chocolate => "巧克力棕",
            MaskColorPreset.CreamGradient => "奶油渐变（多色混合）",
            _ => "奶油蛋糕（淡黄）"
        };
    }

    /// <summary>
    /// 获取配色方案的背景画刷（用于遮罩背景与提醒涟漪特效）。
    /// </summary>
    public static IBrush GetBackgroundBrush(MaskColorPreset preset)
    {
        return preset switch
        {
            MaskColorPreset.CreamCake => CreamCakeBackground,
            MaskColorPreset.Strawberry => StrawberryBackground,
            MaskColorPreset.Chocolate => ChocolateBackground,
            MaskColorPreset.CreamGradient => CreamGradientBackground,
            _ => CreamCakeBackground
        };
    }

    /// <summary>
    /// 获取配色方案的文字画刷。
    /// </summary>
    public static IBrush GetTextBrush(MaskColorPreset preset)
    {
        return preset switch
        {
            MaskColorPreset.CreamCake => CreamCakeText,
            MaskColorPreset.Strawberry => StrawberryText,
            MaskColorPreset.Chocolate => ChocolateText,
            MaskColorPreset.CreamGradient => CreamGradientText,
            _ => CreamCakeText
        };
    }

    /// <summary>
    /// 获取配色方案的显示名称列表（与 <see cref="All"/> 顺序一致）。
    /// </summary>
    public static IReadOnlyList<string> GetNames()
    {
        var names = new List<string>(All.Count);
        foreach (var preset in All)
        {
            names.Add(GetName(preset));
        }

        return names;
    }
}
