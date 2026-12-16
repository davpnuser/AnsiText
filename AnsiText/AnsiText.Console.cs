using System.Text;

namespace AnsiText;

public static partial class AnsiText
{
    private const string SyncStart = "\x1b[?2026h";
    private const string SyncEnd = "\x1b[?2026l";
    private const string HideCursor = "\x1b[?25l";
    private const string ShowCursor = "\x1b[?25h";

    public static void Write(this object? thing, bool error = false)
    {
        var stringToWrite = thing?.ToString() ?? string.Empty;
        GetWriter(error).WriteLine(stringToWrite);
    }

    public static void ClearLine(bool error = false)
    {
        if (IsRedirected(error))
            return;

        var writer = GetWriter(error);
        if (SupportsAnsiCursor(error))
        {
            writer.Write("\r\x1b[2K");
            return;
        }

        if (TryGetCursorPosition(out _, out var top))
            ClearConsoleRow(writer, top);
    }

    public static void ClearLinesAbove(int count, bool error = false)
    {
        if (count <= 0 || IsRedirected(error))
            return;

        var writer = GetWriter(error);
        if (SupportsAnsiCursor(error))
        {
            writer.Write($"\x1b[{count}A\r\x1b[J");
            return;
        }

        if (TryGetCursorPosition(out _, out var top))
        {
            var startRow = Math.Max(0, top - count);
            for (var r = startRow; r <= top; r++)
                ClearConsoleRow(writer, r);
            Console.SetCursorPosition(0, startRow);
        }
    }

    public static void ReplaceLastLine(this object? thing, bool error = false)
    {
        var text = thing?.ToString() ?? string.Empty;
        var writer = GetWriter(error);

        if (IsRedirected(error))
        {
            writer.WriteLine(text);
            return;
        }

        if (SupportsAnsiCursor(error))
        {
            writer.Write($"{SyncStart}\x1b[1A\r{text}\x1b[0K\n{SyncEnd}");
            return;
        }

        if (TryGetCursorPosition(out _, out var top))
        {
            var targetRow = Math.Max(0, top - 1);
            BlitConsoleRow(writer, targetRow, text);
            writer.WriteLine();
        }
        else
        {
            writer.WriteLine(text);
        }
    }

    public static void ReplaceLastLines(this string? text, int linesToReplace, bool error = false)
    {
        SplitLines(text).ReplaceLastLines(linesToReplace, error);
    }

    public static void ReplaceLastLines(this IEnumerable<string> lines, int linesToReplace, bool error = false)
    {
        ArgumentNullException.ThrowIfNull(lines);
        if (linesToReplace < 0)
            throw new ArgumentOutOfRangeException(nameof(linesToReplace), "Line count cannot be negative.");

        var writer = GetWriter(error);
        var items = lines as IReadOnlyList<string> ?? [.. lines];

        if (IsRedirected(error))
        {
            foreach (var line in items)
                writer.WriteLine(line);
            return;
        }

        if (SupportsAnsiCursor(error))
        {
            var sb = new StringBuilder();
            sb.Append(SyncStart);
            if (linesToReplace > 0)
                sb.Append($"\x1b[{linesToReplace}A\r");

            for (var i = 0; i < items.Count; i++)
                sb.Append($"{items[i]}\x1b[0K\n");

            if (items.Count < linesToReplace)
                sb.Append("\x1b[J");

            sb.Append(SyncEnd);
            writer.Write(sb.ToString());
            return;
        }

        if (linesToReplace > 0 && TryGetCursorPosition(out _, out var top))
        {
            var startRow = Math.Max(0, top - linesToReplace);
            for (var i = 0; i < items.Count; i++)
                BlitConsoleRow(writer, startRow + i, items[i]);

            for (var r = startRow + items.Count; r <= top; r++)
                ClearConsoleRow(writer, r);

            Console.SetCursorPosition(0, Math.Clamp(startRow + items.Count, 0, Math.Max(0, Console.BufferHeight - 1)));
        }
        else
        {
            foreach (var line in items)
                writer.WriteLine(line);
        }
    }

    public static void WriteTop(this object? thing, int rowOffset = 0, bool error = false)
    {
        if (rowOffset < 0)
            throw new ArgumentOutOfRangeException(nameof(rowOffset), "Row offset cannot be negative.");

        var text = thing?.ToString() ?? string.Empty;
        if (IsRedirected(error))
        {
            GetWriter(error).WriteLine(text);
            return;
        }

        SetBufferTop(rowOffset, text);
        PresentBuffer(error);
    }

    public static void ReplaceTopLine(this object? thing, int rowOffset = 0, bool error = false)
    {
        thing.WriteTop(rowOffset, error);
    }

    public static void ReplaceTopLines(this string? text, int count = -1, int startRowOffset = 0, bool error = false)
    {
        SplitLines(text).ReplaceTopLines(count, startRowOffset, error);
    }

    public static void ReplaceTopLines(this IEnumerable<string> lines, int count = -1, int startRowOffset = 0, bool error = false)
    {
        ArgumentNullException.ThrowIfNull(lines);
        if (startRowOffset < 0)
            throw new ArgumentOutOfRangeException(nameof(startRowOffset), "Row offset cannot be negative.");

        var items = lines as IReadOnlyList<string> ?? [.. lines];
        var total = count < 0 ? items.Count : count;

        if (IsRedirected(error))
        {
            var writer = GetWriter(error);
            for (var i = 0; i < total; i++)
                writer.WriteLine(i < items.Count ? items[i] : string.Empty);
            return;
        }

        for (var i = 0; i < total; i++)
        {
            var content = i < items.Count ? items[i] : string.Empty;
            SetBufferTop(startRowOffset + i, content);
        }

        PresentBuffer(error);
    }

    public static void WriteBottom(this object? thing, int offsetFromBottom = 0, bool error = false)
    {
        if (offsetFromBottom < 0)
            throw new ArgumentOutOfRangeException(nameof(offsetFromBottom), "Offset from bottom cannot be negative.");

        var text = thing?.ToString() ?? string.Empty;
        if (IsRedirected(error))
        {
            GetWriter(error).WriteLine(text);
            return;
        }

        SetBufferBottom(offsetFromBottom, text);
        PresentBuffer(error);
    }

    public static void ReplaceBottomLine(this object? thing, int offsetFromBottom = 0, bool error = false)
    {
        thing.WriteBottom(offsetFromBottom, error);
    }

    public static void ReplaceBottomLines(this string? text, int count = -1, bool error = false)
    {
        SplitLines(text).ReplaceBottomLines(count, error);
    }

    public static void ReplaceBottomLines(this IEnumerable<string> lines, int count = -1, bool error = false)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var items = lines as IReadOnlyList<string> ?? [.. lines];
        var total = count < 0 ? items.Count : count;

        if (IsRedirected(error))
        {
            var writer = GetWriter(error);
            for (var i = 0; i < total; i++)
                writer.WriteLine(i < items.Count ? items[i] : string.Empty);
            return;
        }

        for (var i = 0; i < total; i++)
        {
            var offsetFromBottom = total - 1 - i;
            var content = i < items.Count ? items[i] : string.Empty;
            SetBufferBottom(offsetFromBottom, content);
        }

        PresentBuffer(error);
    }

    private static string AddTag(
        this string text,
        string tag,
        string tagColor,
        bool addBold = false,
        bool addBlinking = false)
    {
        var tagString = $"{tag} ";

        if (addBold)
            tagString = tagString.Bold();

        if (addBlinking)
            tagString = tagString.Blinking();

        var tagged = tagString.Foreground(tagColor) + text;
        return tagged;
    }

    public static string AddInfoTag(this string text)
    {
        return text.AddTag("[INFO]", "#219bd9");
    }

    public static string AddSuccessTag(this string text)
    {
        return text.AddTag("[SUCCESS]", "#33c41a");
    }

    public static string AddWarningTag(this string text)
    {
        return text.AddTag("[WARNING]", "#f0830e", addBold: true);
    }

    public static string AddErrorTag(this string text)
    {
        return text.AddTag("[ERROR]", "#d8000c", addBold: true);
    }

    public static string AddCriticalTag(this string text)
    {
        return text.AddTag("[CRITICAL]", "#ff2e63", addBold: true, addBlinking: true);
    }

    public static void WriteInfo(this string text, bool writeError = false)
    {
        text.AddInfoTag().Write(error: writeError);
    }

    public static void WriteSuccess(this string text, bool writeError = false)
    {
        text.AddSuccessTag().Write(error: writeError);
    }

    public static void WriteWarning(this string text, bool writeOut = false)
    {
        text.AddWarningTag().Write(error: !writeOut);
    }

    public static void WriteError(this string text, bool writeOut = false)
    {
        text.AddErrorTag().Write(error: !writeOut);
    }

    public static void WriteCritical(this string text, bool writeOut = false)
    {
        text.AddCriticalTag().Write(error: !writeOut);
    }
}