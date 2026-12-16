using System.Runtime.InteropServices;

namespace AnsiText;

public static partial class AnsiText
{
    private const int StdOutputHandle = -11;
    private const int StdErrorHandle = -12;
    private const uint EnableVirtualTerminalProcessing = 0x0004;

    [LibraryImport("kernel32.dll", SetLastError = true)]
    private static partial nint GetStdHandle(int nStdHandle);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetConsoleMode(nint hConsoleHandle, out uint lpMode);

    private static TextWriter GetWriter(bool error)
    {
        return error ? Console.Error : Console.Out;
    }

    private static bool IsRedirected(bool error)
    {
        return error ? Console.IsErrorRedirected : Console.IsOutputRedirected;
    }

    private static bool SupportsAnsiCursor(bool error)
    {
        if (IsRedirected(error))
            return false;

        if (!OperatingSystem.IsWindows())
            return !string.Equals(Environment.GetEnvironmentVariable("TERM"), "dumb", StringComparison.OrdinalIgnoreCase);

        var handle = GetStdHandle(error ? StdErrorHandle : StdOutputHandle);
        return handle != nint.Zero && handle != new nint(-1) && GetConsoleMode(handle, out var mode) && (mode & EnableVirtualTerminalProcessing) != 0;
    }

    private static int GetWindowHeight()
    {
        try
        {
            return Math.Max(1, Console.WindowHeight);
        }
        catch (Exception ex) when (ex is IOException or PlatformNotSupportedException)
        {
            return 24;
        }
    }

    private static int GetWindowWidth()
    {
        try
        {
            return Math.Max(1, Console.WindowWidth);
        }
        catch (Exception ex) when (ex is IOException or PlatformNotSupportedException)
        {
            return 80;
        }
    }

    private static int GetWindowTop()
    {
        try
        {
            return Math.Max(0, Console.WindowTop);
        }
        catch (Exception ex) when (ex is IOException or PlatformNotSupportedException)
        {
            return 0;
        }
    }

    private static bool TryGetCursorPosition(out int left, out int top)
    {
        try
        {
            (left, top) = Console.GetCursorPosition();
            return true;
        }
        catch (Exception ex) when (ex is IOException or PlatformNotSupportedException)
        {
            left = 0;
            top = 0;
            return false;
        }
    }

    private static void ClearConsoleRow(TextWriter writer, int row)
    {
        var clampedRow = Math.Clamp(row, 0, Math.Max(0, Console.BufferHeight - 1));
        var width = Math.Max(0, GetWindowWidth() - 1);
        Console.SetCursorPosition(0, clampedRow);
        writer.Write(new string(' ', width));
        Console.SetCursorPosition(0, clampedRow);
    }

    private static void BlitConsoleRow(TextWriter writer, int row, string text)
    {
        var clampedRow = Math.Clamp(row, 0, Math.Max(0, Console.BufferHeight - 1));
        var maxWidth = Math.Max(0, GetWindowWidth() - 1);
        var visibleLen = Config.StripAnsi(text).EnumerateRunes().Count();
        var pad = Math.Max(0, maxWidth - visibleLen);
        var line = pad > 0 ? text + new string(' ', pad) : text;

        Console.SetCursorPosition(0, clampedRow);
        writer.Write(line);
    }

    private static string[] SplitLines(string? text)
    {
        return string.IsNullOrEmpty(text) ? [string.Empty] : text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
    }
}