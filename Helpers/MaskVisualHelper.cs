using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace ClassIsland.AZSPlusPlugin.Helpers;

/// <summary>
/// 用于在运行时定位并调整 ClassIsland 原生提醒遮罩（SlantedMaskControl）颜色的工具。
/// </summary>
public static class MaskVisualHelper
{
    /// <summary>
    /// 原生遮罩背景控件使用的样式类名。
    /// </summary>
    public const string MaskBackgroundClass = "mask-bg";

    private const string AccentMaskBrushResourceKey = "AccentFillColorDefaultBrush";

    private static readonly Dictionary<Type, PropertyInfo?> FillPropertyCache = new();

    /// <summary>
    /// 判断控件是否为原生提醒遮罩的背景控件。
    /// </summary>
    public static bool IsMaskBackgroundControl(Control control)
    {
        return control.Classes.Contains(MaskBackgroundClass);
    }

    /// <summary>
    /// 在可视化树中查找全部原生提醒遮罩背景控件。
    /// </summary>
    public static IEnumerable<Control> FindMaskBackgroundControls(Visual root)
    {
        return root.GetVisualDescendants().OfType<Control>().Where(IsMaskBackgroundControl);
    }

    /// <summary>
    /// 查找与指定提醒内容控件同属一个遮罩容器的原生遮罩背景控件。
    /// </summary>
    public static Control? FindMaskBackgroundSibling(Visual content)
    {
        for (var current = content; current != null; current = current.GetVisualParent())
        {
            if (current is Panel panel)
            {
                return panel.Children.OfType<Control>().FirstOrDefault(IsMaskBackgroundControl);
            }
        }

        return null;
    }

    /// <summary>
    /// 获取原生遮罩背景控件的填充画刷。
    /// </summary>
    public static IBrush? GetFill(Control control)
    {
        var property = GetFillProperty(control.GetType());
        if (property == null)
        {
            return null;
        }

        try
        {
            return property.GetValue(control) as IBrush;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// 设置原生遮罩背景控件的填充画刷（传入 null 表示透明）。
    /// </summary>
    public static void SetFill(Control control, IBrush? brush)
    {
        var property = GetFillProperty(control.GetType());
        if (property == null)
        {
            return;
        }

        try
        {
            property.SetValue(control, brush);
        }
        catch
        {
            // 主题结构发生变化时不阻断提醒流程。
        }
    }

    /// <summary>
    /// 获取 ClassIsland 主题中提醒遮罩使用的默认强调色画刷。
    /// </summary>
    public static IBrush? FindAccentMaskBrush()
    {
        var application = Application.Current;
        if (application == null)
        {
            return null;
        }

        return application.TryFindResource(AccentMaskBrushResourceKey, out var value) ? value as IBrush : null;
    }

    private static PropertyInfo? GetFillProperty(Type type)
    {
        if (FillPropertyCache.TryGetValue(type, out var cached))
        {
            return cached;
        }

        var property = type.GetProperty("Fill", BindingFlags.Public | BindingFlags.Instance);
        if (property != null && !typeof(IBrush).IsAssignableFrom(property.PropertyType))
        {
            property = null;
        }

        FillPropertyCache[type] = property;
        return property;
    }
}

/// <summary>
/// 记录已被插件接管的原生遮罩背景控件，避免被遮罩隐藏服务覆盖。
/// </summary>
public static class MaskFillClaims
{
    private static readonly HashSet<Control> ClaimedControls = new();

    /// <summary>
    /// 判断控件是否已被插件接管颜色。
    /// </summary>
    public static bool IsClaimed(Control control)
    {
        return ClaimedControls.Contains(control);
    }

    /// <summary>
    /// 由插件接管指定控件的颜色。
    /// </summary>
    public static void Claim(Control control)
    {
        ClaimedControls.Add(control);
    }

    /// <summary>
    /// 释放对指定控件的接管。
    /// </summary>
    public static void Release(Control control)
    {
        ClaimedControls.Remove(control);
    }
}
