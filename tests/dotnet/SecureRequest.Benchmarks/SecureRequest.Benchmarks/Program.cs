
using System.Diagnostics;
using SecureRequest.Security;

namespace SecureRequest.Benchmarks;

internal static class Program
{
    private const int Samples = 30;

    private static readonly int[] EntryCounts =
    [
        1_000,
        10_000,
        50_000
    ];

    private static void Main()
    {
        Console.WriteLine("SecureRequest - Replay Store Benchmarks");
        Console.WriteLine("========================================");
        Console.WriteLine();

        Console.WriteLine($"Samples por cenário: {Samples}");
        Console.WriteLine();

        Console.WriteLine(
            "| Entradas | Implementação | Mediana (ms) | Alocação (bytes) |");

        Console.WriteLine("|---:|---|---:|---:|");

        foreach (var entryCount in EntryCounts)
        {
            RunBenchmark<DictionaryReplayStore>(
                entryCount,
                "Dictionary");

            RunBenchmark<PriorityQueueReplayStore>(
                entryCount,
                "PriorityQueue");

            RunBenchmark<ProductionReplayStore>(
                entryCount,
                "Production");
        }

        Console.WriteLine();
        Console.WriteLine("Benchmark concluído.");
    }

    private static void RunBenchmark<TStore>(
        int entryCount,
        string implementation)
        where TStore : IBenchmarkReplayStore, new()
    {
        var durations = new double[Samples];
        var allocations = new long[Samples];

        for (var sample = 0; sample < Samples; sample++)
        {
            var store = new TStore();

            store.Seed(entryCount);

            var requestId = Guid.NewGuid();
            var expiresAt = DateTimeOffset.UtcNow.AddMinutes(5);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            var allocatedBefore =
                GC.GetAllocatedBytesForCurrentThread();

            var stopwatch = Stopwatch.StartNew();

            var result = store.TryConsume(requestId, expiresAt);

            stopwatch.Stop();

            var allocatedAfter =
                GC.GetAllocatedBytesForCurrentThread();

            if (!result)
            {
                throw new InvalidOperationException(
                    "The benchmark request was unexpectedly rejected.");
            }

            durations[sample] = stopwatch.Elapsed.TotalMilliseconds;

            allocations[sample] =
                allocatedAfter - allocatedBefore;
        }

        Array.Sort(durations);

        var median = durations[Samples / 2];
        var averageAllocation = allocations.Average();

        Console.WriteLine(
            $"| {entryCount:N0} | {implementation} | " +
            $"{median:F4} | {averageAllocation:F0} |");
    }
}

internal interface IBenchmarkReplayStore
{
    void Seed(int count);

    bool TryConsume(
        Guid requestId,
        DateTimeOffset expiresAt);
}

/// <summary>
/// Executes benchmarks against the actual production implementation.
/// </summary>
internal sealed class ProductionReplayStore : IBenchmarkReplayStore
{
    private readonly InMemoryReplayProtectionStore _store = new();

    public void Seed(int count)
    {
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(5);

        for (var index = 0; index < count; index++)
        {
            var result = _store.TryConsumeAsync(
                Guid.NewGuid(),
                expiresAt).GetAwaiter().GetResult();

            if (!result)
            {
                throw new InvalidOperationException(
                    "Could not seed the production replay store.");
            }
        }
    }

    public bool TryConsume(
        Guid requestId,
        DateTimeOffset expiresAt)
    {
        return _store.TryConsumeAsync(
            requestId,
            expiresAt).GetAwaiter().GetResult();
    }
}

/// <summary>
/// Reference implementation using a dictionary and full expiration scan.
/// </summary>
internal sealed class DictionaryReplayStore : IBenchmarkReplayStore
{
    private readonly Dictionary<Guid, DateTimeOffset> _requests = [];

    private readonly Lock _lock = new();

    public void Seed(int count)
    {
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(5);

        for (var index = 0; index < count; index++)
        {
            _requests.Add(Guid.NewGuid(), expiresAt);
        }
    }

    public bool TryConsume(
        Guid requestId,
        DateTimeOffset expiresAt)
    {
        lock (_lock)
        {
            var now = DateTimeOffset.UtcNow;

            RemoveExpiredEntries(now);

            if (expiresAt <= now)
                return false;

            if (_requests.ContainsKey(requestId))
                return false;

            _requests.Add(requestId, expiresAt);

            return true;
        }
    }

    private void RemoveExpiredEntries(DateTimeOffset now)
    {
        var expiredIds = _requests
            .Where(entry => entry.Value <= now)
            .Select(entry => entry.Key)
            .ToArray();

        foreach (var id in expiredIds)
            _requests.Remove(id);
    }
}

/// <summary>
/// Reference implementation using a dictionary and priority queue.
/// </summary>
internal sealed class PriorityQueueReplayStore : IBenchmarkReplayStore
{
    private readonly Dictionary<Guid, DateTimeOffset> _requests = [];

    private readonly PriorityQueue<Guid, DateTimeOffset> _expirationQueue = new();

    private readonly Lock _lock = new();

    public void Seed(int count)
    {
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(5);

        for (var index = 0; index < count; index++)
        {
            var requestId = Guid.NewGuid();

            _requests.Add(requestId, expiresAt);
            _expirationQueue.Enqueue(requestId, expiresAt);
        }
    }

    public bool TryConsume(
        Guid requestId,
        DateTimeOffset expiresAt)
    {
        lock (_lock)
        {
            var now = DateTimeOffset.UtcNow;

            RemoveExpiredEntries(now);

            if (expiresAt <= now)
                return false;

            if (_requests.ContainsKey(requestId))
                return false;

            _requests.Add(requestId, expiresAt);
            _expirationQueue.Enqueue(requestId, expiresAt);

            return true;
        }
    }

    private void RemoveExpiredEntries(DateTimeOffset now)
    {
        while (_expirationQueue.TryPeek(
            out var queuedRequestId,
            out var expiration))
        {
            if (expiration > now)
                break;

            _expirationQueue.Dequeue();

            if (_requests.TryGetValue(
                queuedRequestId,
                out var currentExpiration) &&
                currentExpiration == expiration)
            {
                _requests.Remove(queuedRequestId);
            }
        }
    }
}
