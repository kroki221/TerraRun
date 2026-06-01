using System.Net.Http.Json;

internal static class RequestFactory
{
    public static RequestSpec Create(Random random)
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
}
