using System.Globalization;

namespace AnsiText;

public static partial class AnsiText
{
    private const string Reset = "\x1b[0m";

    private static string WrapStyle(this string text, string openCode)
    {
        return string.IsNullOrEmpty(text) || !Config.IsStyleEnabled
            ? text
            : $"{openCode}{text}{Reset}";
    }

    private static string WrapColor(this string text, string openCode)
    {
        return string.IsNullOrEmpty(text) || !Config.IsColorEnabled
            ? text
            : $"{openCode}{text}{Reset}";
    }

    public static string Bold(this string text)
    {
        return text.WrapStyle("\x1b[1m");
    }

    public static string Dim(this string text)
    {
        return text.WrapStyle("\x1b[2m");
    }

    public static string Italic(this string text)
    {
        return text.WrapStyle("\x1b[3m");
    }

    public static string Understrike(this string text)
    {
        return text.WrapStyle("\x1b[4m");
    }

    public static string Blinking(this string text)
    {
        return text.WrapStyle("\x1b[5m");
    }

    public static string FastBlinking(this string text)
    {
        return text.WrapStyle("\x1b[6m");
    }

    public static string Inverted(this string text)
    {
        return text.WrapStyle("\x1b[7m");
    }

    public static string Strikethrough(this string text)
    {
        return text.WrapStyle("\x1b[9m");
    }

    public static string Overline(this string text)
    {
        return text.WrapStyle("\x1b[53m");
    }

    public static string Link(this string text, string url)
    {
        return string.IsNullOrEmpty(text)
            ? text
            : string.IsNullOrWhiteSpace(url)
            ? throw new ArgumentException("URL cannot be null or empty.", nameof(url))
            : url.IndexOfAny(['\r', '\n', '\x1b']) >= 0
            ? throw new ArgumentException("URL cannot contain control or escape characters.", nameof(url))
            : $"\x1b]8;;{url}\x1b\\{text}\x1b]8;;\x1b\\";
    }

    public static string Foreground4Bit(this string text, int code)
    {
        return code is (< 30 or > 37) and (< 90 or > 97)
            ? throw new ArgumentOutOfRangeException(nameof(code), "Use 30-37 or 90-97 for 4-bit foreground ANSI codes.")
            : text.WrapColor($"\x1b[{code}m");
    }

    public static string Foreground8Bit(this string text, byte index)
    {
        return text.WrapColor($"\x1b[38;5;{index}m");
    }

    public static string Foreground(this string text, byte r, byte g, byte b)
    {
        return text.WrapColor($"\x1b[38;2;{r};{g};{b}m");
    }

    public static string Foreground(this string text, uint hex)
    {
        var r = (byte)((hex >> 16) & 0xFF);
        var g = (byte)((hex >> 8) & 0xFF);
        var b = (byte)(hex & 0xFF);
        return text.Foreground(r, g, b);
    }

    public static string Foreground(this string text, string colorOrHex)
    {
        var parsed = ResolveColor(colorOrHex);
        return text.Foreground(parsed);
    }

    public static string Foreground(this string text, AnsiColor color)
    {
        return text.Foreground(color.ToHex());
    }

    public static string Background4Bit(this string text, int code)
    {
        return code is (< 40 or > 47) and (< 100 or > 107)
            ? throw new ArgumentOutOfRangeException(nameof(code), "Use 40-47 or 100-107 for 4-bit background ANSI codes.")
            : text.WrapColor($"\x1b[{code}m");
    }

    public static string Background8Bit(this string text, byte index)
    {
        return text.WrapColor($"\x1b[48;5;{index}m");
    }

    public static string Background(this string text, byte r, byte g, byte b)
    {
        return text.WrapColor($"\x1b[48;2;{r};{g};{b}m");
    }

    public static string Background(this string text, uint hex)
    {
        var r = (byte)((hex >> 16) & 0xFF);
        var g = (byte)((hex >> 8) & 0xFF);
        var b = (byte)(hex & 0xFF);
        return text.Background(r, g, b);
    }

    public static string Background(this string text, string colorOrHex)
    {
        var parsed = ResolveColor(colorOrHex);
        return text.Background(parsed);
    }

    public static string Background(this string text, AnsiColor color)
    {
        return text.Background(color.ToHex());
    }

    internal static (byte R, byte G, byte B) ResolveRgb(string colorOrHex)
    {
        var packed = ResolveColor(colorOrHex);
        return ((byte)((packed >> 16) & 0xFF), (byte)((packed >> 8) & 0xFF), (byte)(packed & 0xFF));
    }

    private static uint ResolveColor(string colorOrHex)
    {
        if (string.IsNullOrWhiteSpace(colorOrHex))
            throw new ArgumentException("Color or hex value cannot be null or empty.", nameof(colorOrHex));

        var trimmed = colorOrHex.Trim();
        return !trimmed.StartsWith('#') && AnsiColors.TryGetHex(trimmed, out var namedHex) ? ParseHex(namedHex) : ParseHex(trimmed);
    }

    private static uint ParseHex(string hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
            throw new ArgumentException("Hex color cannot be null or empty.", nameof(hex));

        var cleaned = hex.Trim().TrimStart('#');

        switch (cleaned.Length)
        {
            case 2:
                {
                    return !byte.TryParse(cleaned, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var gray)
                        ? throw new ArgumentException("Invalid 2-character hex color.", nameof(hex))
                        : ((uint)gray << 16) | ((uint)gray << 8) | gray;
                }
            case 3:
                {
                    if (!uint.TryParse(cleaned, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb3))
                        throw new ArgumentException("Invalid 3-character hex color.", nameof(hex));

                    var r = (rgb3 >> 8) & 0xF;
                    var g = (rgb3 >> 4) & 0xF;
                    var b = rgb3 & 0xF;

                    var r8 = (r << 4) | r;
                    var g8 = (g << 4) | g;
                    var b8 = (b << 4) | b;

                    return (r8 << 16) | (g8 << 8) | b8;
                }
            case 6:
                {
                    return !uint.TryParse(cleaned, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb6)
                        ? throw new ArgumentException("Invalid 6-character hex color.", nameof(hex))
                        : rgb6;
                }
            default:
                throw new ArgumentException(
                    "Expected a named color or a 2, 3, or 6 character hex color (e.g., \"crimson\", \"#80\", \"#f80\", or \"#FF8800\").",
                    nameof(hex));
        }
    }
}