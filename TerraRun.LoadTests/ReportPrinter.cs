internal static class ReportPrinter
{
    public static void Print(LoadTestResult result)
    {
        var total = result.Success + result.Errors;
        var sorted = result.LatenciesMs.OrderBy(value => value).ToArray();
        var rps = total / Math.Max(result.Elapsed.TotalSeconds, 0.001);

        Console.WriteLine("Summary");
        Console.WriteLine($"Total requests:  {total}");
        Console.WriteLine($"Successful:      {result.Success}");
        Console.WriteLine($"Errors:          {result.Errors}");
        Console.WriteLine($"RPS:             {rps:F2}");
        Console.WriteLine($"Avg latency:     {Statistics.Average(sorted):F2} ms");
        Console.WriteLine($"Min latency:     {(sorted.Length == 0 ? 0 : sorted[0]):F2} ms");
        Console.WriteLine($"P50 latency:     {Statistics.Percentile(sorted, 50):F2} ms");
        Console.WriteLine($"P95 latency:     {Statistics.Percentile(sorted, 95):F2} ms");
        Console.WriteLine($"P99 latency:     {Statistics.Percentile(sorted, 99):F2} ms");
        Console.WriteLine($"Max latency:     {(sorted.Length == 0 ? 0 : sorted[^1]):F2} ms");
        Console.WriteLine();

        Console.WriteLine("Per endpoint");
        Console.WriteLine("| Endpoint | Requests | Errors | Avg, ms | P95, ms |");
        Console.WriteLine("|---|---:|---:|---:|---:|");
        foreach (var (endpoint, stats) in result.EndpointStats)
        {
            var endpointLatencies = stats.Latencies.ToArray().OrderBy(value => value).ToArray();
            Console.WriteLine($"| {endpoint} | {stats.Total} | {stats.Errors} | {Statistics.Average(endpointLatencies):F2} | {Statistics.Percentile(endpointLatencies, 95):F2} |");
        }
    }
}
