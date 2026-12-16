using System.Collections.Concurrent;

namespace AnsiText;

public enum AnsiColor
{
    Black,
    White,
    Silver,
    Gray,
    DarkGray,
    LightGray,
    Red,
    DarkRed,
    Crimson,
    Coral,
    Salmon,
    Tomato,
    Orange,
    DarkOrange,
    Gold,
    Yellow,
    LightYellow,
    Lime,
    Green,
    DarkGreen,
    SpringGreen,
    Mint,
    Olive,
    Teal,
    Cyan,
    Aqua,
    SkyBlue,
    DeepSkyBlue,
    Blue,
    RoyalBlue,
    Navy,
    Indigo,
    Purple,
    Violet,
    Orchid,
    Magenta,
    Fuchsia,
    Pink,
    HotPink,
    DeepPink,
    Brown,
    Sienna,
    Tan,
    Beige,
    Wheat,
    Ivory
}

public static class AnsiColors
{
    private static readonly ConcurrentDictionary<string, string> Registry = new(StringComparer.OrdinalIgnoreCase)
    {
        ["black"] = "#000000",
        ["white"] = "#FFFFFF",
        ["silver"] = "#C0C0C0",
        ["gray"] = "#808080",
        ["grey"] = "#808080",
        ["darkgray"] = "#555555",
        ["darkgrey"] = "#555555",
        ["lightgray"] = "#D3D3D3",
        ["lightgrey"] = "#D3D3D3",
        ["red"] = "#FF0000",
        ["darkred"] = "#8B0000",
        ["crimson"] = "#DC143C",
        ["coral"] = "#FF7F50",
        ["salmon"] = "#FA8072",
        ["tomato"] = "#FF6347",
        ["orange"] = "#FFA500",
        ["darkorange"] = "#FF8C00",
        ["gold"] = "#FFD700",
        ["yellow"] = "#FFFF00",
        ["lightyellow"] = "#FFFFE0",
        ["lime"] = "#00FF00",
        ["green"] = "#008000",
        ["darkgreen"] = "#006400",
        ["springgreen"] = "#00FF7F",
        ["mint"] = "#98FF98",
        ["olive"] = "#808000",
        ["teal"] = "#008080",
        ["cyan"] = "#00FFFF",
        ["aqua"] = "#00FFFF",
        ["skyblue"] = "#87CEEB",
        ["deepskyblue"] = "#00BFFF",
        ["blue"] = "#0000FF",
        ["royalblue"] = "#4169E1",
        ["navy"] = "#000080",
        ["indigo"] = "#4B0082",
        ["purple"] = "#800080",
        ["violet"] = "#EE82EE",
        ["orchid"] = "#DA70D6",
        ["magenta"] = "#FF00FF",
        ["fuchsia"] = "#FF00FF",
        ["pink"] = "#FFC0CB",
        ["hotpink"] = "#FF69B4",
        ["deeppink"] = "#FF1493",
        ["brown"] = "#A52A2A",
        ["sienna"] = "#A0522D",
        ["tan"] = "#D2B48C",
        ["beige"] = "#F5F5DC",
        ["wheat"] = "#F5DEB3",
        ["ivory"] = "#FFFFF0"
    };

    public static IReadOnlyDictionary<string, string> All => Registry;

    public static string ToHex(this AnsiColor color)
    {
        var key = color.ToString();
        return Registry.TryGetValue(key, out var hex)
            ? hex
            : throw new ArgumentOutOfRangeException(nameof(color), color, "Unknown AnsiColor value.");
    }

    public static string ToColorName(this AnsiColor color)
    {
        return color.ToString().ToLowerInvariant();
    }

    public static void Register(string name, string hex)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Color name cannot be null or empty.", nameof(name));
        if (string.IsNullOrWhiteSpace(hex))
            throw new ArgumentException("Hex value cannot be null or empty.", nameof(hex));

        Registry[NormalizeName(name)] = hex.Trim();
    }

    public static bool TryGetHex(string? name, out string hex)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            hex = string.Empty;
            return false;
        }

        return Registry.TryGetValue(NormalizeName(name), out hex!);
    }

    private static string NormalizeName(string name)
    {
        return name.Trim().Replace("_", string.Empty).Replace("-", string.Empty).Replace(" ", string.Empty);
    }
}