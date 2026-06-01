using System.Collections.Concurrent;

internal sealed record RequestSpec(string Name, Func<HttpClient, Task<HttpResponseMessage>> Send);

internal sealed record LoadTestResult(
    int Users,
    TimeSpan Elapsed,
    int Success,
    int Errors,
    double[] LatenciesMs,
    IReadOnlyDictionary<string, EndpointStats> EndpointStats);

internal sealed class EndpointStats
{
    public ConcurrentBag<double> Latencies { get; } = [];
    public int Total;
    public int Errors;

    public void Add(double latencyMs, bool ok)
    {
        Latencies.Add(latencyMs);
        Interlocked.Increment(ref Total);
        if (!ok)
            Interlocked.Increment(ref Errors);
    }
}

internal static class MockCells
{
    public static readonly MockCell[] All = Enumerable.Range(0, 80)
        .Select(index => new MockCell(
            CellId: $"8a11aa6a35{index:000}ff",
            OwnerUserId: index % 5 + 1,
            Boundary:
            [
                new BoundaryPoint(56.83 + index * 0.0001, 60.60 + index * 0.0001),
                new BoundaryPoint(56.831 + index * 0.0001, 60.601 + index * 0.0001),
                new BoundaryPoint(56.832 + index * 0.0001, 60.600 + index * 0.0001)
            ]))
        .ToArray();
}

internal sealed record MockCell(string CellId, int OwnerUserId, BoundaryPoint[] Boundary);

internal sealed record BoundaryPoint(double Latitude, double Longitude);
