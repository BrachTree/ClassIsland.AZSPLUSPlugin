using System.Text;

namespace ClassIsland.AZSPlusPlugin.Helpers;

/// <summary>
/// 打字机动画（逐字显示 / 逐字删除）的时间与文字切分计算。
/// 独立成纯函数便于复用与测试，不依赖 UI。
/// </summary>
public static class TypewriterAnimation
{
    /// <summary>
    /// 根据该句显示时长计算打字机动画总时长（毫秒）：约为显示时长的一半，
    /// 并限制在 80ms~4000ms 之间，避免极短时长下看不清、极长时长下打字过慢。
    /// 总时长小于显示时长，因此不会拖慢切换间隔。
    /// </summary>
    /// <param name="displayDurationSeconds">该句的显示时长（秒）。</param>
    public static double GetTypingDurationMs(double displayDurationSeconds)
        => Math.Clamp(displayDurationSeconds * 1000 * 0.5, 80, 4000);

    /// <summary>
    /// 按「字素」数量统计字符串长度（UTF-16 代理对按 1 个字符计算）。
    /// </summary>
    /// <param name="text">要统计的文本。</param>
    public static int CountRunes(string? text)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        int count = 0;
        foreach (var _ in text.EnumerateRunes()) count++;
        return count;
    }

    /// <summary>
    /// 按「字素」切分文本，返回每个字素结束处的 UTF-16 索引（首元素固定为 0）。
    /// 例如 "a😀" 返回 [0, 1, 3]，用于按字素安全截取文本。
    /// </summary>
    /// <param name="text">要切分的文本。</param>
    public static int[] GetRuneBoundaries(string? text)
    {
        if (string.IsNullOrEmpty(text)) return [0];

        var boundaries = new List<int>(text.Length + 1) { 0 };
        int chars = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            chars += rune.Utf16SequenceLength;
            boundaries.Add(chars);
        }
        return boundaries.ToArray();
    }

    /// <summary>
    /// 逐字显示到第 <paramref name="shown"/> 个字素时的文本（末尾带光标）。
    /// </summary>
    /// <param name="text">完整文本。</param>
    /// <param name="boundaries"><see cref="GetRuneBoundaries"/> 的结果。</param>
    /// <param name="shown">已显示的字素数。</param>
    /// <param name="caret">末尾光标。</param>
    public static string BuildTypingFrame(string text, int[] boundaries, int shown, string caret)
    {
        int count = boundaries.Length - 1;
        shown = Math.Clamp(shown, 0, count);
        return text[..boundaries[shown]] + caret;
    }

    /// <summary>
    /// 逐字删除到只剩 <paramref name="remaining"/> 个字素时的文本（末尾带光标）。
    /// </summary>
    /// <param name="text">完整文本。</param>
    /// <param name="boundaries"><see cref="GetRuneBoundaries"/> 的结果。</param>
    /// <param name="remaining">剩余的字素数。</param>
    /// <param name="caret">末尾光标。</param>
    public static string BuildDeletingFrame(string text, int[] boundaries, int remaining, string caret)
    {
        int count = boundaries.Length - 1;
        remaining = Math.Clamp(remaining, 0, count);
        return text[..boundaries[remaining]] + caret;
    }

    /// <summary>
    /// 把打字机动画总时长按「删除旧文本的字符数」与「输入新文本的字符数」比例拆分：
    /// 先删除旧文本、再输入新文本，两段加起来等于总时长。
    /// 只有删除或只有输入时，总时长全部分配给存在的一段。
    /// </summary>
    /// <param name="totalMs">动画总时长（毫秒）。</param>
    /// <param name="deleteCount">要删除的旧文本字符数。</param>
    /// <param name="typeCount">要输入的新文本字符数。</param>
    public static (double DeleteMs, double TypeMs) SplitTypingDuration(double totalMs, int deleteCount, int typeCount)
    {
        if (totalMs <= 0) return (0, 0);
        deleteCount = Math.Max(0, deleteCount);
        typeCount = Math.Max(0, typeCount);

        if (deleteCount == 0 && typeCount == 0) return (0, 0);
        if (deleteCount == 0) return (0, totalMs);
        if (typeCount == 0) return (totalMs, 0);

        double deleteMs = totalMs * deleteCount / (deleteCount + typeCount);
        return (deleteMs, totalMs - deleteMs);
    }

    /// <summary>
    /// 根据动画进度（0~1）计算已完成处理的字符数：
    /// 进度为 0 时也至少处理 1 个字符，进度到达 1 时全部处理完。
    /// 逐字显示时表示已显示的字符数，逐字删除时表示已删除的字符数。
    /// </summary>
    /// <param name="progress">动画进度，0~1。</param>
    /// <param name="total">字符总数。</param>
    public static int GetRevealCount(double progress, int total)
    {
        if (total <= 0) return 0;
        if (progress >= 1) return total;
        return Math.Clamp((int)Math.Ceiling(progress * total), 1, total);
    }
}
