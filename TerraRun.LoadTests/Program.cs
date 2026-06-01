var options = LoadTestOptions.Parse(args);
await using var mockBackend = options.UseMockBackend ? await MockBackend.StartAsync(options) : null;

Console.WriteLine("TerraRun backend load test");
Console.WriteLine($"Mode:            {options.Mode}");
Console.WriteLine($"Base URL:        {options.BaseUrl}");
Console.WriteLine($"Virtual users:   {options.Users}");
Console.WriteLine($"Warmup:          {options.WarmupSeconds}s");
Console.WriteLine($"Duration:        {options.DurationSeconds}s");
Console.WriteLine();

if (options.WarmupSeconds > 0)
{
    Console.WriteLine("Warmup...");
    await LoadTestRunner.RunAsync(options, measured: false);
}

Console.WriteLine("Running measured load...");
var result = await LoadTestRunner.RunAsync(options, measured: true);

Console.WriteLine();
ReportPrinter.Print(result);
