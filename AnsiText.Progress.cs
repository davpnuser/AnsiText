using System.Text;

namespace AnsiText;

public enum ProgressState
{
    None = 0,
    Normal = 1,
    Error = 2,
    Indeterminate = 3,
    Warning = 4
}

public enum TextAlignment
{
    Left,
    Center,
    Right
}

public static partial class AnsiText
{
    public static string FormatProgress(ProgressState state, int progress = 0)
    {
        return state switch
        {
            ProgressState.None or ProgressState.Indeterminate => $"\x1b]9;4;{(int)state}\x1b\\",
            ProgressState.Normal or ProgressState.Error or ProgressState.Warning =>
                $"\x1b]9;4;{(int)state};{Math.Clamp(progress, 0, 100)}\x1b\\",
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, "Unknown ProgressState value.")
        };
    }

    public static void SetProgress(ProgressState state, int progress = 0, bool error = false)
    {
        if (!SupportsAnsiCursor(error))
            return;

        GetWriter(error).Write(FormatProgress(state, progress));
    }

    public static void SetProgress(int progress, bool error = false)
    {
        SetProgress(ProgressState.Normal, progress, error);
    }

    public static void SetProgress(double fraction, bool error = false)
    {
        var percent = (int)Math.Round(Math.Clamp(fraction, 0.0, 1.0) * 100.0);
        SetProgress(ProgressState.Normal, percent, error);
    }

    public static void SetProgressIndeterminate(bool error = false)
    {
        SetProgress(ProgressState.Indeterminate, 0, error);
    }

    public static void SetProgressError(int progress = 100, bool error = false)
    {
        SetProgress(ProgressState.Error, progress, error);
    }

    public static void SetProgressWarning(int progress = 100, bool error = false)
    {
        SetProgress(ProgressState.Warning, progress, error);
    }

    public static void ClearProgress(bool error = false)
    {
        SetProgress(ProgressState.None, 0, error);
    }

    public static string ProgressBar(
        double fraction,
        string? text = null,
        string startColor = "#00b4d8",
        string endColor = "#90e0ef",
        string? unfilledColor = "#2a2a2a",
        string? textColor = null,
        TextAlignment alignment = TextAlignment.Center,
        int? width = null)
    {
        var unfilled = string.IsNullOrWhiteSpace(unfilledColor)
            ? ((byte, byte, byte)?)null
            : ResolveRgb(unfilledColor);

        var fg = string.IsNullOrWhiteSpace(textColor)
            ? ((byte, byte, byte)?)null
            : ResolveRgb(textColor);

        return ProgressBar(fraction, text, [ResolveRgb(startColor), ResolveRgb(endColor)], unfilled, fg, alignment, width);
    }

    public static string ProgressBar(
        double fraction,
        string? text,
        AnsiColor startColor,
        AnsiColor endColor,
        AnsiColor? unfilledColor = null,
        AnsiColor? textColor = null,
        TextAlignment alignment = TextAlignment.Center,
        int? width = null)
    {
        return ProgressBar(
            fraction,
            text,
            startColor.ToHex(),
            endColor.ToHex(),
            unfilledColor?.ToHex(),
            textColor?.ToHex(),
            alignment,
            width);
    }

    public static string ProgressBar(
        int percent,
        string? text = null,
        string startColor = "#00b4d8",
        string endColor = "#90e0ef",
        string? unfilledColor = "#2a2a2a",
        string? textColor = null,
        TextAlignment alignment = TextAlignment.Center,
        int? width = null)
    {
        return ProgressBar(percent / 100.0, text, startColor, endColor, unfilledColor, textColor, alignment, width);
    }

    public static string ProgressBar(
        int current,
        int total,
        string? text = null,
        string startColor = "#00b4d8",
        string endColor = "#90e0ef",
        string? unfilledColor = "#2a2a2a",
        string? textColor = null,
        TextAlignment alignment = TextAlignment.Center,
        int? width = null)
    {
        var fraction = total <= 0 ? 0.0 : (double)current / total;
        return ProgressBar(fraction, text, startColor, endColor, unfilledColor, textColor, alignment, width);
    }

    public static string ProgressBar(
        double fraction,
        string? text,
        IReadOnlyList<(byte R, byte G, byte B)> stops,
        (byte R, byte G, byte B)? unfilledRgb = null,
        (byte R, byte G, byte B)? textRgb = null,
        TextAlignment alignment = TextAlignment.Center,
        int? width = null)
    {
        ArgumentNullException.ThrowIfNull(stops);
        if (stops.Count == 0)
            throw new ArgumentException("Provide at least one color stop.", nameof(stops));

        var clamped = Math.Clamp(fraction, 0.0, 1.0);
        var targetWidth = Math.Max(1, width ?? GetWindowWidth());
        var filledCount = (int)Math.Clamp(Math.Round(clamped * targetWidth), 0, targetWidth);

        var buffer = new Rune[targetWidth];
        var space = new Rune(' ');
        Array.Fill(buffer, space);

        if (!string.IsNullOrEmpty(text))
        {
            var clean = Config.StripAnsi(text).Replace('\r', ' ').Replace('\n', ' ');
            var textRunes = new List<Rune>(clean.Length);
            foreach (var rune in clean.EnumerateRunes())
            {
                if (textRunes.Count >= targetWidth)
                    break;
                textRunes.Add(rune);
            }

            var startCol = alignment switch
            {
                TextAlignment.Left => 0,
                TextAlignment.Center => Math.Max(0, (targetWidth - textRunes.Count) / 2),
                TextAlignment.Right => Math.Max(0, targetWidth - textRunes.Count),
                _ => throw new ArgumentOutOfRangeException(nameof(alignment), alignment, "Unknown TextAlignment value.")
            };

            for (var i = 0; i < textRunes.Count && startCol + i < targetWidth; i++)
                buffer[startCol + i] = textRunes[i];
        }

        if (!Config.IsColorEnabled)
        {
            var plain = new StringBuilder(targetWidth);
            for (var i = 0; i < targetWidth; i++)
            {
                if (buffer[i] != space)
                    plain.Append(buffer[i]);
                else
                    plain.Append(i < filledCount ? '=' : '-');
            }
            return plain.ToString();
        }

        var sb = new StringBuilder(targetWidth * 4);
        (byte R, byte G, byte B)? activeBg = null;
        (byte R, byte G, byte B)? activeFg = null;

        for (var i = 0; i < targetWidth; i++)
        {
            (byte R, byte G, byte B)? desiredBg;
            if (i < filledCount)
            {
                var t = targetWidth <= 1 ? 0.0 : (double)i / (targetWidth - 1);
                desiredBg = InterpolateStops(stops, t);
            }
            else
            {
                desiredBg = unfilledRgb;
            }

            (byte R, byte G, byte B)? desiredFg = null;
            if (buffer[i] != space)
            {
                if (textRgb is { } explicitFg)
                {
                    desiredFg = explicitFg;
                }
                else if (desiredBg is { } bg)
                {
                    var luminance = (0.299 * bg.R) + (0.587 * bg.G) + (0.114 * bg.B);
                    desiredFg = luminance > 140 ? ((byte)0, (byte)0, (byte)0) : ((byte)255, (byte)255, (byte)255);
                }
            }

            if (activeBg != desiredBg || activeFg != desiredFg)
            {
                if (desiredBg is null && desiredFg is null)
                {
                    sb.Append(Reset);
                }
                else
                {
                    if (activeBg != desiredBg)
                    {
                        if (desiredBg is { } bg)
                            sb.Append($"\x1b[48;2;{bg.R};{bg.G};{bg.B}m");
                        else
                            sb.Append("\x1b[49m");
                    }

                    if (activeFg != desiredFg)
                    {
                        if (desiredFg is { } fg)
                            sb.Append($"\x1b[38;2;{fg.R};{fg.G};{fg.B}m");
                        else
                            sb.Append("\x1b[39m");
                    }
                }

                activeBg = desiredBg;
                activeFg = desiredFg;
            }

            sb.Append(buffer[i]);
        }

        if (activeBg is not null || activeFg is not null)
            sb.Append(Reset);

        return sb.ToString();
    }
}