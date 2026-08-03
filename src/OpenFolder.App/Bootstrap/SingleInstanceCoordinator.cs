namespace OpenFolder.App.Bootstrap;

public sealed class SingleInstanceCoordinator : IAsyncDisposable
{
    private readonly Semaphore ownership;
    private readonly EventWaitHandle activation;
    private readonly EventWaitHandle stop = new(false, EventResetMode.AutoReset);
    private readonly Task? listener;
    private bool disposed;

    private SingleInstanceCoordinator(
        Semaphore ownership,
        EventWaitHandle activation,
        bool isPrimary,
        Action activationRequested)
    {
        this.ownership = ownership;
        this.activation = activation;
        IsPrimary = isPrimary;
        if (isPrimary)
        {
            listener = Task.Run(() => Listen(activationRequested));
        }
        else
        {
            activation.Set();
        }
    }

    public bool IsPrimary { get; }

    public static SingleInstanceCoordinator Acquire(
        string scope,
        Action activationRequested)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scope);
        ArgumentNullException.ThrowIfNull(activationRequested);
        string safeScope = string.Concat(scope.Select(character =>
            char.IsAsciiLetterOrDigit(character) ? character : '-'));
        string prefix = $@"Local\OpenFolder-{safeScope}";
        var ownership = new Semaphore(1, 1, $"{prefix}-ownership");
        var activation = new EventWaitHandle(
            false,
            EventResetMode.AutoReset,
            $"{prefix}-activate");
        bool isPrimary = ownership.WaitOne(0);
        return new SingleInstanceCoordinator(
            ownership,
            activation,
            isPrimary,
            activationRequested);
    }

    public async ValueTask DisposeAsync()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        if (IsPrimary)
        {
            stop.Set();
            if (listener is not null)
            {
                await listener;
            }

            ownership.Release();
        }

        stop.Dispose();
        activation.Dispose();
        ownership.Dispose();
    }

    private void Listen(Action activationRequested)
    {
        WaitHandle[] handles = [activation, stop];
        while (WaitHandle.WaitAny(handles) == 0)
        {
            try
            {
                activationRequested();
            }
            catch
            {
                // A foreground activation failure must not end instance ownership.
            }
        }
    }
}
