using System.Text.RegularExpressions;

namespace AnsiText;

public static partial class Config
{
    public static bool IsNoColorEnvSet =>
        !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("NO_COLOR"));

    public static bool? Color { get; set; }
    public static bool? Style { get; set; }
    public static bool DisableStylesWithNoColor { get; set; } = false;
    public static bool IsColorEnabled => Color ?? !IsNoColorEnvSet;
    public static bool IsStyleEnabled =>
        Style ?? !(DisableStylesWithNoColor && !IsColorEnabled);

    [GeneratedRegex(@"\x1b\[[0-9;]*[A-Za-z]|\x1b\]8;;[^\x1b]*\x1b\\", RegexOptions.Compiled)]
    private static partial Regex AnsiEscapeRegex();

    public static string StripAnsi(string? text)
    {
        return string.IsNullOrEmpty(text) ? string.Empty : AnsiEscapeRegex().Replace(text, string.Empty);
    }
}