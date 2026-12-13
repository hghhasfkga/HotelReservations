namespace HotelReservation.Desktop.Services;

/// <summary>
/// Sérialise les opérations asynchrones qui partagent un même DbContext.
/// EF Core n'autorise pas deux opérations simultanées sur une même instance de contexte.
/// </summary>
public sealed class AsyncGate
{
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    public async Task<IDisposable> LockAsync()
    {
        await _semaphore.WaitAsync();
        return new Releaser(_semaphore);
    }

    public async Task RunAsync(Func<Task> operation)
    {
        using var handle = await LockAsync();
        await operation();
    }

    public async Task<T> RunAsync<T>(Func<Task<T>> operation)
    {
        using var handle = await LockAsync();
        return await operation();
    }

    private sealed class Releaser : IDisposable
    {
        private SemaphoreSlim? _semaphore;

        public Releaser(SemaphoreSlim semaphore) => _semaphore = semaphore;

        public void Dispose()
            => Interlocked.Exchange(ref _semaphore, null)?.Release();
    }
}
