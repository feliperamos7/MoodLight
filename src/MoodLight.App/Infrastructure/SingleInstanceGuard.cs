namespace MoodLight.App.Infrastructure;

/// <summary>
/// Guarantees a single running instance per Windows session. A second launch signals the first
/// one (named event) so it can show the overlay, then exits. No polling: the first instance waits
/// on the event through the thread pool.
/// </summary>
internal sealed class SingleInstanceGuard : IDisposable
{
    private const string MutexName = @"Local\MoodLight.SingleInstance";
    private const string EventName = @"Local\MoodLight.Activate";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle? _activateEvent;
    private RegisteredWaitHandle? _registeredWait;

    private SingleInstanceGuard(Mutex mutex, EventWaitHandle? activateEvent, bool isFirstInstance)
    {
        _mutex = mutex;
        _activateEvent = activateEvent;
        IsFirstInstance = isFirstInstance;
    }

    public bool IsFirstInstance { get; }

    public static SingleInstanceGuard Acquire()
    {
        var mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
        var activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, EventName);
        return new SingleInstanceGuard(mutex, activateEvent, createdNew);
    }

    /// <summary>Called by the second instance before exiting.</summary>
    public void SignalFirstInstance() => _activateEvent?.Set();

    /// <summary>Invokes <paramref name="onActivate"/> (on a pool thread) when another launch happens.</summary>
    public void ListenForActivation(Action onActivate)
    {
        if (_activateEvent is null || !IsFirstInstance) return;
        _registeredWait = ThreadPool.RegisterWaitForSingleObject(
            _activateEvent, (_, _) => onActivate(), null, Timeout.Infinite, executeOnlyOnce: false);
    }

    public void Dispose()
    {
        _registeredWait?.Unregister(null);
        _activateEvent?.Dispose();
        if (IsFirstInstance)
        {
            try { _mutex.ReleaseMutex(); } catch (ApplicationException) { /* not owned by this thread */ }
        }
        _mutex.Dispose();
    }
}
