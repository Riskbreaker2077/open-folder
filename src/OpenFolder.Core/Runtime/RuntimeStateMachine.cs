namespace OpenFolder.Core.Runtime;

public sealed class RuntimeSnapshotChangedEventArgs(RuntimeSnapshot snapshot) : EventArgs
{
    public RuntimeSnapshot Snapshot { get; } =
        snapshot ?? throw new ArgumentNullException(nameof(snapshot));
}

public sealed class RuntimeStateMachine
{
    private readonly object syncRoot = new();
    private RuntimeSnapshot current = RuntimeSnapshot.Starting();

    public event EventHandler<RuntimeSnapshotChangedEventArgs>? SnapshotChanged;

    public RuntimeSnapshot Current
    {
        get
        {
            lock (syncRoot)
            {
                return current;
            }
        }
    }

    public void TransitionTo(RuntimeSnapshot next)
    {
        ArgumentNullException.ThrowIfNull(next);

        RuntimeState previousState;
        lock (syncRoot)
        {
            previousState = current.State;
            if (!IsAllowed(previousState, next.State))
            {
                throw new InvalidOperationException(
                    $"Invalid runtime transition: {previousState} -> {next.State}.");
            }

            current = next;
        }

        SnapshotChanged?.Invoke(this, new RuntimeSnapshotChangedEventArgs(next));
    }

    private static bool IsAllowed(RuntimeState from, RuntimeState to)
    {
        return (from, to) switch
        {
            (RuntimeState.Starting, RuntimeState.Sharing) => true,
            (RuntimeState.Starting, RuntimeState.NoPrivateNetwork) => true,
            (RuntimeState.Starting, RuntimeState.Error) => true,
            (RuntimeState.Sharing, RuntimeState.Stopped) => true,
            (RuntimeState.Sharing, RuntimeState.Error) => true,
            (RuntimeState.Sharing, RuntimeState.NoPrivateNetwork) => true,
            (RuntimeState.Stopped, RuntimeState.Starting) => true,
            (RuntimeState.NoPrivateNetwork, RuntimeState.Starting) => true,
            (RuntimeState.Error, RuntimeState.Starting) => true,
            _ => false,
        };
    }
}
