using System.Text;

namespace AnsiText;

public static partial class AnsiText
{
    public static string Gradient(this string text, string startColor, string endColor, bool background = false)
    {
        return text.Gradient([ResolveRgb(startColor), ResolveRgb(endColor)], background);
    }

    public static string Gradient(this string text, AnsiColor startColor, AnsiColor endColor, bool background = false)
    {
        return text.Gradient(startColor.ToHex(), endColor.ToHex(), background);
    }

    public static string Gradient(this string text, params string[] colorStops)
    {
        ArgumentNullException.ThrowIfNull(colorStops);
        if (colorStops.Length == 0)
            throw new ArgumentException("Provide at least one color stop.", nameof(colorStops));

        var stops = new (byte R, byte G, byte B)[colorStops.Length];
        for (var i = 0; i < colorStops.Length; i++)
            stops[i] = ResolveRgb(colorStops[i]);

        return text.Gradient(stops, background: false);
    }

    public static string Gradient(this string text, params AnsiColor[] colorStops)
    {
        ArgumentNullException.ThrowIfNull(colorStops);
        if (colorStops.Length == 0)
            throw new ArgumentException("Provide at least one color stop.", nameof(colorStops));

        var hexStops = new string[colorStops.Length];
        for (var i = 0; i < colorStops.Length; i++)
            hexStops[i] = colorStops[i].ToHex();

        return text.Gradient(hexStops);
    }

    public static string BackgroundGradient(this string text, string startColor, string endColor)
    {
        return text.Gradient(startColor, endColor, background: true);
    }

    public static string BackgroundGradient(this string text, AnsiColor startColor, AnsiColor endColor)
    {
        return text.Gradient(startColor.ToHex(), endColor.ToHex(), background: true);
    }

    public static string BackgroundGradient(this string text, params string[] colorStops)
    {
        ArgumentNullException.ThrowIfNull(colorStops);
        if (colorStops.Length == 0)
            throw new ArgumentException("Provide at least one color stop.", nameof(colorStops));

        var stops = new (byte R, byte G, byte B)[colorStops.Length];
        for (var i = 0; i < colorStops.Length; i++)
            stops[i] = ResolveRgb(colorStops[i]);

        return text.Gradient(stops, background: true);
    }

    public static string BackgroundGradient(this string text, params AnsiColor[] colorStops)
    {
        ArgumentNullException.ThrowIfNull(colorStops);
        if (colorStops.Length == 0)
            throw new ArgumentException("Provide at least one color stop.", nameof(colorStops));

        var hexStops = new string[colorStops.Length];
        for (var i = 0; i < colorStops.Length; i++)
            hexStops[i] = colorStops[i].ToHex();

        return text.BackgroundGradient(hexStops);
    }

    public static string FullLineGradient(this string? text, string startColor, string endColor, int? width = null)
    {
        return text.FullLineGradient([ResolveRgb(startColor), ResolveRgb(endColor)], width);
    }

    public static string FullLineGradient(this string? text, AnsiColor startColor, AnsiColor endColor, int? width = null)
    {
        return text.FullLineGradient(startColor.ToHex(), endColor.ToHex(), width);
    }
    public static string FullLineGradient(this string? text, params string[] colorStops)
    {
        ArgumentNullException.ThrowIfNull(colorStops);
        if (colorStops.Length == 0)
            throw new ArgumentException("Provide at least one color stop.", nameof(colorStops));

        var stops = new (byte R, byte G, byte B)[colorStops.Length];
        for (var i = 0; i < colorStops.Length; i++)
            stops[i] = ResolveRgb(colorStops[i]);

        return text.FullLineGradient(stops);
    }

    public static string FullLineGradient(this string? text, params AnsiColor[] colorStops)
    {
        ArgumentNullException.ThrowIfNull(colorStops);
        if (colorStops.Length == 0)
            throw new ArgumentException("Provide at least one color stop.", nameof(colorStops));

        var hexStops = new string[colorStops.Length];
        for (var i = 0; i < colorStops.Length; i++)
            hexStops[i] = colorStops[i].ToHex();

        return text.FullLineGradient(hexStops);
    }

    public static string FullLineGradient(this string? text, IReadOnlyList<(byte R, byte G, byte B)> stops, int? width = null)
    {
        ArgumentNullException.ThrowIfNull(stops);
        if (stops.Count == 0)
            throw new ArgumentException("Provide at least one color stop.", nameof(stops));

        var raw = text ?? string.Empty;
        if (!Config.IsColorEnabled)
            return raw;

        var targetWidth = Math.Max(1, width ?? GetWindowWidth());
        var lines = SplitLines(raw);
        var sb = new StringBuilder();

        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0)
                sb.Append('\n');

            var line = lines[i];
            var visibleLength = Config.StripAnsi(line).EnumerateRunes().Count();
            var padding = Math.Max(0, targetWidth - visibleLength);
            var paddedLine = padding > 0 ? line + new string(' ', padding) : line;

            sb.Append(paddedLine.Gradient(stops, background: true));
        }

        return sb.ToString();
    }

    public static string Gradient(this string text, IReadOnlyList<(byte R, byte G, byte B)> stops, bool background = false)
    {
        ArgumentNullException.ThrowIfNull(stops);
        if (stops.Count == 0)
            throw new ArgumentException("Provide at least one color stop.", nameof(stops));

        if (string.IsNullOrEmpty(text) || !Config.IsColorEnabled)
            return text;

        if (stops.Count == 1)
        {
            var (r, g, b) = stops[0];
            return background ? text.Background(r, g, b) : text.Foreground(r, g, b);
        }

        var runes = new List<Rune>();
        var colorableCount = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            runes.Add(rune);
            if (rune.Value is not ('\r' or '\n'))
                colorableCount++;
        }

        if (colorableCount == 0)
            return text;

        var mode = background ? 48 : 38;
        var sb = new StringBuilder(text.Length * 4);
        (byte R, byte G, byte B)? lastRgb = null;
        var colorIndex = 0;

        foreach (var rune in runes)
        {
            if (rune.Value is '\r' or '\n')
            {
                if (lastRgb is not null)
                {
                    sb.Append(Reset);
                    lastRgb = null;
                }

                sb.Append(rune);
                continue;
            }

            var t = colorableCount == 1 ? 0.0 : (double)colorIndex / (colorableCount - 1);
            var rgb = InterpolateStops(stops, t);

            if (lastRgb != rgb)
            {
                sb.Append($"\x1b[{mode};2;{rgb.R};{rgb.G};{rgb.B}m");
                lastRgb = rgb;
            }

            sb.Append(rune);
            colorIndex++;
        }

        if (lastRgb is not null)
            sb.Append(Reset);

        return sb.ToString();
    }

    internal static (byte R, byte G, byte B) InterpolateStops(IReadOnlyList<(byte R, byte G, byte B)> stops, double t)
    {
        if (stops.Count == 1)
            return stops[0];

        t = Math.Clamp(t, 0.0, 1.0);
        var scaled = t * (stops.Count - 1);
        var index = Math.Min((int)Math.Floor(scaled), stops.Count - 2);
        var localT = scaled - index;

        var (R, G, B) = stops[index];
        var b = stops[index + 1];

        var r = (byte)Math.Round(R + ((b.R - R) * localT));
        var g = (byte)Math.Round(G + ((b.G - G) * localT));
        var bl = (byte)Math.Round(B + ((b.B - B) * localT));
        return (r, g, bl);
    }
}