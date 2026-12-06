using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ClassIsland.AZSPlusPlugin.Helpers;

namespace ClassIsland.AZSPlusPlugin.Views;

/// <summary>
/// 生日强提醒遮罩上显示的自定义内容。
/// 若成功定位到 ClassIsland 自带遮罩背景控件，则直接接管其底色（保留原生圆角与展开动画）；
/// 否则绘制一个带回退底色的圆角条。
/// </summary>
public class BirthdayMaskContent : UserControl
{
    /// <summary>
    /// 回退底色的圆角半径。
    /// </summary>
    public const double FallbackCornerRadius = 10;

    private readonly IBrush _backgroundBrush;
    private readonly Func<bool>? _hideBuiltInMaskProvider;
    private readonly Border _rootBorder;
    private Control? _maskBackgroundControl;
    private IBrush? _originalMaskFill;
    private bool _maskClaimed;

    /// <summary>
    /// 初始化生日强提醒遮罩内容。
    /// </summary>
    /// <param name="text">遮罩上显示的文字。</param>
    /// <param name="backgroundBrush">遮罩底色画刷（同时用于提醒涟漪特效）。</param>
    /// <param name="textBrush">遮罩文字画刷。</param>
    /// <param name="hideBuiltInMaskProvider">查询「是否隐藏自带遮罩」设置的回调。</param>
    public BirthdayMaskContent(string text, IBrush backgroundBrush, IBrush textBrush,
        Func<bool>? hideBuiltInMaskProvider = null)
    {
        _backgroundBrush = backgroundBrush;
        _hideBuiltInMaskProvider = hideBuiltInMaskProvider;

        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Stretch;

        var stack = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 8
        };
        stack.Children.Add(new TextBlock
        {
            Text = "🎂",
            FontSize = 20,
            VerticalAlignment = VerticalAlignment.Center
        });
        stack.Children.Add(new TextBlock
        {
            Text = text,
            FontSize = 19,
            FontWeight = FontWeight.Bold,
            Foreground = textBrush,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        stack.Children.Add(new TextBlock
        {
            Text = "🎉",
            FontSize = 20,
            VerticalAlignment = VerticalAlignment.Center
        });

        _rootBorder = new Border
        {
            Background = backgroundBrush,
            CornerRadius = new CornerRadius(FallbackCornerRadius),
            Padding = new Thickness(20, 0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Child = stack
        };

        Content = _rootBorder;
        AttachedToVisualTree += (_, _) => AttachToBuiltInMask();
        DetachedFromVisualTree += (_, _) => DetachFromBuiltInMask();
    }

    /// <summary>
    /// 是否已接管 ClassIsland 自带遮罩背景控件的颜色。
    /// </summary>
    public bool IsBuiltInMaskOverridden => _maskClaimed;

    private void AttachToBuiltInMask()
    {
        try
        {
            _maskBackgroundControl = MaskVisualHelper.FindMaskBackgroundSibling(this);
            if (_maskBackgroundControl == null)
            {
                return;
            }

            _originalMaskFill = MaskVisualHelper.GetFill(_maskBackgroundControl);
            MaskFillClaims.Claim(_maskBackgroundControl);
            _maskClaimed = true;
            MaskVisualHelper.SetFill(_maskBackgroundControl, _backgroundBrush);
            // 原生遮罩背景已经着色，不再需要回退底色，以免遮住原生圆角。
            _rootBorder.Background = null;
        }
        catch
        {
            // 接管失败时保留回退底色即可。
        }
    }

    private void DetachFromBuiltInMask()
    {
        if (!_maskClaimed || _maskBackgroundControl == null)
        {
            return;
        }

        try
        {
            var hideBuiltInMask = _hideBuiltInMaskProvider?.Invoke() == true;
            MaskVisualHelper.SetFill(_maskBackgroundControl, hideBuiltInMask ? null : _originalMaskFill);
        }
        catch
        {
            // 恢复失败不影响提醒结束流程。
        }
        finally
        {
            MaskFillClaims.Release(_maskBackgroundControl);
            _maskClaimed = false;
            _maskBackgroundControl = null;
        }
    }
}
