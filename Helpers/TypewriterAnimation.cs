namespace ClassIsland.AZSMYPlugin.Helpers;

/// <summary>
/// 打字机动画（逐字显示）的时间计算。
/// 独立成纯函数便于复用与测试，不依赖 UI。
/// </summary>
public static class TypewriterAnimation
{
    /// <summary>
    /// 根据该句显示时长计算打字总时长（毫秒）：约为显示时长的一半，
    /// 并限制在 80ms~4000ms 之间，避免极短时长下看不清、极长时长下打字过慢。
    /// 打字总时长小于显示时长，因此不会拖慢切换间隔。
    /// </summary>
    /// <param name="displayDurationSeconds">该句的显示时长（秒）。</param>
    public static double GetTypingDurationMs(double displayDurationSeconds)
        => Math.Clamp(displayDurationSeconds * 1000 * 0.5, 80, 4000);

    /// <summary>
    /// 根据打字进度（0~1）计算应显示的字符数：
    /// 进度为 0 时也至少显示 1 个字，进度到达 1 时全部显示。
    /// </summary>
    /// <param name="progress">打字进度，0~1。</param>
    /// <param name="total">字符总数。</param>
    public static int GetRevealCount(double progress, int total)
    {
        if (total <= 0) return 0;
        if (progress >= 1) return total;
        return Math.Clamp((int)Math.Ceiling(progress * total), 1, total);
    }
}
