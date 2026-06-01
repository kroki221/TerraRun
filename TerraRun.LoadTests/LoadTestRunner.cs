using System.Collections.Concurrent;
using System.Diagnostics;

internal static class LoadTestRunner
{
    public static async Task<LoadTestResult> RunAsync(LoadTestOptions options, bool measured)
    {
        var handler = new SocketsHttpHandler
        {
            MaxConnectionsPerServer = int.MaxValue,
            PooledConnectionLifetime = TimeSpan.FromMinutes(5)
        };

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri(options.BaseUrl),
            Timeout = TimeSpan.FromSeconds(10)
        };

        var runSeconds = measured ? options.DurationSeconds : options.WarmupSeconds;
        var stopAt = DateTime.UtcNow.AddSeconds(runSeconds);
        var latencies = new ConcurrentBag<double>();
        var endpointStats = new ConcurrentDictionary<string, EndpointStats>();
        var success = 0;
        var errors = 0;

        var stopwatch = Stopwatch.StartNew();
        var workers = Enumerable.Range(0, options.Users)
            .Select(workerId => Task.Run(async () =>
            {
                var random = new Random(Environment.TickCount + workerId);
                while (DateTime.UtcNow < stopAt)
                {
                    var request = RequestFactory.Create(random, options);
                    var started = Stopwatch.GetTimestamp();
                    var ok = false;

                    try
                    {
                        using var response = await request.Send(httpClient);
                        ok = response.IsSuccessStatusCode;
                    }
                    catch
                    {
                        ok = false;
                    }

                    if (!measured)
                        continue;

                    var elapsedMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
                    latencies.Add(elapsedMs);
                    endpointStats.GetOrAdd(request.Name, _ => new EndpointStats()).Add(elapsedMs, ok);

                    if (ok)
                        Interlocked.Increment(ref success);
                    else
                        Interlocked.Increment(ref errors);
                }
            }))
            .ToArray();

        await Task.WhenAll(workers);
        stopwatch.Stop();

        return new LoadTestResult(
            options.Users,
            stopwatch.Elapsed,
            success,
            errors,
            latencies.ToArray(),
            endpointStats.OrderBy(pair => pair.Key).ToDictionary(pair => pair.Key, pair => pair.Value));
    }
}
