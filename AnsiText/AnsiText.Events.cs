namespace AnsiText;

public sealed record TerminalResizeEventArgs(int OldWidth, int OldHeight, int NewWidth, int NewHeight);

public static partial class AnsiText
{
    private static readonly object EventLock = new();
    private static CancellationTokenSource? _resizeCts;
    private static CancellationTokenSource? _keyCts;
    private static int _lastKnownWidth = -1;
    private static int _lastKnownHeight = -1;

    public static event Action<TerminalResizeEventArgs>? OnResize;
    public static event Action<ConsoleKeyInfo>? OnKeyPress;

    public static bool IsResizeWatcherRunning
    {
        get
        {
            lock (EventLock)
                return _resizeCts is { IsCancellationRequested: false };
        }
    }

    public static bool IsKeyWatcherRunning
    {
        get
        {
            lock (EventLock)
                return _keyCts is { IsCancellationRequested: false };
        }
    }

    public static void PollEvents(bool checkResize = true, bool checkKeys = true, bool interceptKeys = true)
    {
        if (checkResize)
            CheckResize();

        if (checkKeys)
            CheckKeys(interceptKeys);
    }

    public static void StartEventLoop(
        bool watchResize = true,
        bool watchKeys = true,
        bool interceptKeys = true,
        int resizePollMs = 100,
        int keyPollMs = 15,
        CancellationToken cancellationToken = default)
    {
        if (watchResize)
            StartResizeWatcher(resizePollMs, cancellationToken);

        if (watchKeys)
            StartKeyWatcher(interceptKeys, keyPollMs, cancellationToken);
    }

    public static void StopEventLoop()
    {
        StopResizeWatcher();
        StopKeyWatcher();
    }

    public static void StartResizeWatcher(int pollIntervalMs = 100, CancellationToken cancellationToken = default)
    {
        if (pollIntervalMs < 10)
            throw new ArgumentOutOfRangeException(nameof(pollIntervalMs), "Poll interval must be at least 10 ms.");

        CancellationToken token;
        lock (EventLock)
        {
            _resizeCts?.Cancel();
            _resizeCts?.Dispose();
            _resizeCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            token = _resizeCts.Token;

            _lastKnownWidth = GetWindowWidth();
            _lastKnownHeight = GetWindowHeight();
        }

        _ = Task.Run(async () =>
        {
            try
            {
                using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(pollIntervalMs));
                while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
                    CheckResize();
            }
            catch (OperationCanceledException)
            {
            }
        }, token);
    }

    public static void StopResizeWatcher()
    {
        lock (EventLock)
        {
            _resizeCts?.Cancel();
            _resizeCts?.Dispose();
            _resizeCts = null;
        }
    }

    public static void StartKeyWatcher(bool intercept = true, int pollIntervalMs = 15, CancellationToken cancellationToken = default)
    {
        if (pollIntervalMs < 1)
            throw new ArgumentOutOfRangeException(nameof(pollIntervalMs), "Poll interval must be at least 1 ms.");

        CancellationToken token;
        lock (EventLock)
        {
            _keyCts?.Cancel();
            _keyCts?.Dispose();
            _keyCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            token = _keyCts.Token;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(pollIntervalMs));
                while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
                    CheckKeys(intercept);
            }
            catch (OperationCanceledException)
            {
            }
        }, token);
    }

    public static void StopKeyWatcher()
    {
        lock (EventLock)
        {
            _keyCts?.Cancel();
            _keyCts?.Dispose();
            _keyCts = null;
        }
    }

    private static void CheckResize()
    {
        var width = GetWindowWidth();
        var height = GetWindowHeight();

        int oldWidth;
        int oldHeight;
        lock (EventLock)
        {
            if (_lastKnownWidth < 0 || _lastKnownHeight < 0)
            {
                _lastKnownWidth = width;
                _lastKnownHeight = height;
                return;
            }

            if (width == _lastKnownWidth && height == _lastKnownHeight)
                return;

            oldWidth = _lastKnownWidth;
            oldHeight = _lastKnownHeight;
            _lastKnownWidth = width;
            _lastKnownHeight = height;
        }

        InvalidateBuffer();
        OnResize?.Invoke(new TerminalResizeEventArgs(oldWidth, oldHeight, width, height));
    }

    private static void CheckKeys(bool intercept)
    {
        try
        {
            if (Console.IsInputRedirected)
                return;

            while (Console.KeyAvailable)
            {
                var key = Console.ReadKey(intercept);
                OnKeyPress?.Invoke(key);
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException)
        {
        }
    }
}