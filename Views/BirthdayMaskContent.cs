using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace ClassIsland.AZSPlusPlugin.Views;

/// <summary>
/// 生日强提醒的遮罩内容：使用蛋糕色作为遮罩背景，并在文字两侧加上蛋糕与彩带装饰。
/// </summary>
/// <remarks>
/// ClassIsland 的遮罩背景由主题中的 <c>SlantedMaskControl</c> 使用强调色绘制，插件无法直接修改，
/// 因此这里用一块撑满遮罩区域、填充蛋糕色的 <see cref="Border"/> 覆盖在强调色背景之上；
/// 同时向 <see cref="ClassIsland.Core.Models.Notification.NotificationContent.Color"/> 传入相同颜色，
/// 让提醒的涟漪特效也使用蛋糕色。
/// </remarks>
public class BirthdayMaskContent : UserControl
{
    /// <summary>
    /// 蛋糕色（奶油黄），用于遮罩背景与提醒特效。
    /// </summary>
    public const string CakeColorHex = "#FFE3A3";

    /// <summary>
    /// 蛋糕色画刷，同时用于遮罩背景和提醒涟漪特效。
    /// </summary>
    public static readonly SolidColorBrush CakeBackgroundBrush = new(Color.Parse(CakeColorHex));

    /// <summary>
    /// 蛋糕色背景上的深棕色文字画刷。
    /// </summary>
    public static readonly SolidColorBrush CakeTextBrush = new(Color.Parse("#6B4423"));

    /// <summary>
    /// 初始化生日遮罩内容。
    /// </summary>
    /// <param name="text">遮罩文字，例如「生日快乐！」「生日提醒」。</param>
    public BirthdayMaskContent(string text)
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Stretch;

        Content = new Border
        {
            Background = CakeBackgroundBrush,
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(20, 0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Child = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Spacing = 10,
                Children =
                {
                    new TextBlock
                    {
                        Text = "\U0001F382",
                        FontSize = 20,
                        VerticalAlignment = VerticalAlignment.Center
                    },
                    new TextBlock
                    {
                        Text = text,
                        FontSize = 19,
                        FontWeight = FontWeight.SemiBold,
                        Foreground = CakeTextBrush,
                        VerticalAlignment = VerticalAlignment.Center,
                        TextTrimming = TextTrimming.CharacterEllipsis
                    },
                    new TextBlock
                    {
                        Text = "\U0001F389",
                        FontSize = 20,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                }
            }
        };
    }
}
