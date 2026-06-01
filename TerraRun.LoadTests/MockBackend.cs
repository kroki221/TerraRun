using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

internal sealed class MockBackend : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly CancellationTokenSource _cts;
    private readonly Task _serverTask;

    private MockBackend(WebApplication app, CancellationTokenSource cts, Task serverTask)
    {
        _app = app;
        _cts = cts;
        _serverTask = serverTask;
    }

    public static async Task<MockBackend> StartAsync(LoadTestOptions options)
    {
        var cts = new CancellationTokenSource();
        var builder = WebApplication.CreateBuilder();

        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls(options.BaseUrl);
        builder.Services.ConfigureHttpJsonOptions(json =>
        {
            json.SerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        });

        var app = builder.Build();
        MapEndpoints(app);

        var serverTask = app.RunAsync(cts.Token);
        await Task.Delay(500, CancellationToken.None);

        return new MockBackend(app, cts, serverTask);
    }

    public async ValueTask DisposeAsync()
    {
        await _cts.CancelAsync();

        try
        {
            await _serverTask.WaitAsync(TimeSpan.FromSeconds(5));
        }
        catch
        {
            // Shutdown timeout should not hide completed test results.
        }

        await _app.DisposeAsync();
        _cts.Dispose();
    }

    private static void MapEndpoints(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/Auth/register", () => Results.Ok(new
        {
            id = 101,
            username = "load_user",
            email = "load_user@example.com"
        }));

        app.MapPost("/api/Auth/login", () => Results.Ok(new
        {
            id = 101,
            username = "load_user",
            email = "load_user@example.com"
        }));

        app.MapGet("/api/Runs/stats/{userId:int}", (int userId) => Results.Ok(new
        {
            cellsCount = 183,
            totalAreaMeters = 56197.47
        }));

        app.MapGet("/api/Runs/captured-cells", () => Results.Ok(MockCells.All));

        app.MapPost("/api/Runs/{runId:int}/capture", (int runId) => Results.Ok(new
        {
            cellId = "8a11aa6a3507fff",
            ownerUserId = 101,
            boundary = MockCells.All[0].Boundary
        }));

        app.MapGet("/api/Tournaments/{id:int}/leaderboard", (int id) => Results.Ok(new[]
        {
            new { username = "runner_1", cellsCount = 42 },
            new { username = "runner_2", cellsCount = 39 },
            new { username = "runner_3", cellsCount = 31 }
        }));

        app.MapPost("/api/Garmin/webhook", () => Results.Ok(new
        {
            message = "Imported activities: 1."
        }));
    }
}
