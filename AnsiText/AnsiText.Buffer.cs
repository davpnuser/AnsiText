using System.Text;

namespace AnsiText;

public static partial class AnsiText
{
#if NET10_0_OR_GREATER
    private static readonly Lock BufferLock = new();
#else
    private static readonly object BufferLock = new();
#endif
    private static string?[] _frontBuffer = [];
    private static string?[] _backBuffer = [];
    private static int _bufferHeight;
    private static int _bufferWidth;

    public static void BeginBufferFrame(bool clearBackBuffer = false)
    {
        lock (BufferLock)
        {
            var height = GetWindowHeight();
            var width = GetWindowWidth();

            if (height != _bufferHeight || width != _bufferWidth)
            {
                _bufferHeight = height;
                _bufferWidth = width;
                _frontBuffer = new string?[height];
                _backBuffer = new string?[height];
            }
            else if (clearBackBuffer)
            {
                Array.Fill(_backBuffer, null);
            }
        }
    }

    public static void SetBufferLine(int row, object? content)
    {
        if (row < 0)
            return;

        lock (BufferLock)
        {
            EnsureBufferSizedLocked();
            if (row < _backBuffer.Length)
                _backBuffer[row] = content?.ToString() ?? string.Empty;
        }
    }

    public static void SetBufferTop(int rowOffset, object? content)
    {
        SetBufferLine(rowOffset, content);
    }

    public static void SetBufferBottom(int offsetFromBottom, object? content)
    {
        if (offsetFromBottom < 0)
            return;

        lock (BufferLock)
        {
            EnsureBufferSizedLocked();
            var row = _backBuffer.Length - 1 - offsetFromBottom;
            if (row >= 0 && row < _backBuffer.Length)
                _backBuffer[row] = content?.ToString() ?? string.Empty;
        }
    }

    public static void InvalidateBuffer()
    {
        lock (BufferLock)
            Array.Fill(_frontBuffer, null);
    }

    public static void PresentBuffer(bool error = false)
    {
        if (IsRedirected(error))
            return;

        var writer = GetWriter(error);
        var useAnsi = SupportsAnsiCursor(error);

        lock (BufferLock)
        {
            EnsureBufferSizedLocked();

            if (useAnsi)
            {
                var sb = new StringBuilder();
                var anyDirty = false;

                for (var row = 0; row < _backBuffer.Length; row++)
                {
                    var next = _backBuffer[row];
                    if (next is null || string.Equals(next, _frontBuffer[row], StringComparison.Ordinal))
                        continue;

                    if (!anyDirty)
                    {
                        sb.Append(SyncStart).Append(HideCursor).Append("\x1b[s");
                        anyDirty = true;
                    }

                    sb.Append($"\x1b[{row + 1};1H{next}\x1b[0K");
                    _frontBuffer[row] = next;
                }

                if (!anyDirty)
                    return;

                sb.Append("\x1b[u").Append(ShowCursor).Append(SyncEnd);
                writer.Write(sb.ToString());
                return;
            }

            if (!TryGetCursorPosition(out var origLeft, out var origTop))
                return;

            var windowTop = GetWindowTop();
            var moved = false;

            for (var row = 0; row < _backBuffer.Length; row++)
            {
                var next = _backBuffer[row];
                if (next is null || string.Equals(next, _frontBuffer[row], StringComparison.Ordinal))
                    continue;

                BlitConsoleRow(writer, windowTop + row, next);
                _frontBuffer[row] = next;
                moved = true;
            }

            if (moved)
                Console.SetCursorPosition(origLeft, origTop);
        }
    }

    private static void EnsureBufferSizedLocked()
    {
        var height = GetWindowHeight();
        var width = GetWindowWidth();

        if (height != _bufferHeight || width != _bufferWidth || _backBuffer.Length != height)
        {
            _bufferHeight = height;
            _bufferWidth = width;
            _frontBuffer = new string?[height];
            _backBuffer = new string?[height];
        }
    }
}