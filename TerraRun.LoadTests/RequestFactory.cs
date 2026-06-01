using System.Net.Http.Json;

internal static class RequestFactory
{
    public static RequestSpec Create(Random random, LoadTestOptions options)
    {
        return options.UseRealBackend
            ? CreateRealBackendRequest(random, options)
            : CreateMockBackendRequest(random);
    }

    private static RequestSpec CreateMockBackendRequest(Random random)
    {
        return random.Next(7) switch
        {
            0 => new RequestSpec("POST /api/Auth/login", client =>
                client.PostAsJsonAsync("api/Auth/login", new { username = "load_user", password = "password123" })),
            1 => new RequestSpec("POST /api/Auth/register", client =>
                client.PostAsJsonAsync("api/Auth/register", new { username = "load_user", email = "load@example.com", password = "password123" })),
            2 => new RequestSpec("GET /api/Runs/stats", client =>
                client.GetAsync("api/Runs/stats/101")),
            3 => new RequestSpec("GET /api/Runs/captured-cells", client =>
                client.GetAsync("api/Runs/captured-cells")),
            4 => new RequestSpec("POST /api/Runs/capture", client =>
                client.PostAsJsonAsync("api/Runs/1/capture", new { latitude = 56.8389, longitude = 60.6057 })),
            5 => new RequestSpec("GET /api/Tournaments/leaderboard", client =>
                client.GetAsync("api/Tournaments/1/leaderboard")),
            _ => new RequestSpec("POST /api/Garmin/webhook", client =>
                client.PostAsJsonAsync("api/Garmin/webhook", new
                {
                    activities = new[]
                    {
                        new { activityId = "mock-activity-1", garminUserId = "mock-garmin-user", type = "RUNNING" }
                    }
            }))
        };
    }

    private static RequestSpec CreateRealBackendRequest(Random random, LoadTestOptions options)
    {
        return random.Next(6) switch
        {
            0 => new RequestSpec("POST /api/Auth/register", client =>
            {
                var suffix = Guid.NewGuid().ToString("N")[..12];
                return client.PostAsJsonAsync("api/Auth/register", new
                {
                    username = $"load_{suffix}",
                    email = $"load_{suffix}@example.com",
                    password = "password123"
                });
            }),
            1 => new RequestSpec("POST /api/Runs/start", client =>
                client.PostAsJsonAsync("api/Runs/start", options.UserId)),
            2 => new RequestSpec("GET /api/Runs/stats", client =>
                client.GetAsync($"api/Runs/stats/{options.UserId}")),
            3 => new RequestSpec("GET /api/Runs/captured-cells", client =>
                client.GetAsync("api/Runs/captured-cells")),
            4 => new RequestSpec("POST /api/Tournaments/create", client =>
            {
                var suffix = Guid.NewGuid().ToString("N")[..8];
                return client.PostAsJsonAsync("api/Tournaments/create", new
                {
                    name = $"Load tournament {suffix}",
                    startTime = DateTime.UtcNow.AddMinutes(-5),
                    endTime = DateTime.UtcNow.AddHours(1)
                });
            }),
            _ => new RequestSpec("POST /api/Garmin/sync", client =>
                client.PostAsJsonAsync("api/Garmin/sync", new
                {
                    userId = options.UserId,
                    startUtc = DateTime.UtcNow.AddMinutes(-10),
                    endUtc = DateTime.UtcNow,
                    points = new[]
                    {
                        new { timestampUtc = DateTime.UtcNow.AddMinutes(-3), latitude = 56.8389, longitude = 60.6057 },
                        new { timestampUtc = DateTime.UtcNow.AddMinutes(-2), latitude = 56.8392, longitude = 60.6060 },
                        new { timestampUtc = DateTime.UtcNow.AddMinutes(-1), latitude = 56.8395, longitude = 60.6064 }
                    }
                }))
        };
    }
}
