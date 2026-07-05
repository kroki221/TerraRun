using Microsoft.EntityFrameworkCore;
using TerraRun.Api.Data;
using TerraRun.Api.Models;

namespace TerraRun.Api.Services;

public interface IRunAntiCheatService
{
    Task<RunAntiCheatResult> AnalyzeAsync(int runId, CancellationToken cancellationToken = default);
}

public record RunAntiCheatResult(bool IsValid, int Score, string Reason);

public class RunAntiCheatService : IRunAntiCheatService
{
    private const double SuspiciousRunSpeed = 6.5;
    private const double VerySuspiciousRunSpeed = 8.0;
    private const double ImpossibleRunSpeed = 12.0;
    private const int InvalidScore = 10;

    private readonly ApplicationDbContext _context;

    public RunAntiCheatService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<RunAntiCheatResult> AnalyzeAsync(int runId, CancellationToken cancellationToken = default)
    {
        var points = await _context.RunPoints
            .Where(p => p.RunId == runId)
            .OrderBy(p => p.Timestamp)
            .ToListAsync(cancellationToken);

        if (points.Count < 2)
            return new RunAntiCheatResult(true, 0, "Not enough points for anti-cheat analysis.");

        var score = 0;
        var highSpeedSegments = 0;
        var impossibleSpeedSegments = 0;
        var transportSignals = 0;
        var maxSpeed = 0d;

        for (var i = 1; i < points.Count; i++)
        {
            var previous = points[i - 1];
            var current = points[i];
            var seconds = (current.Timestamp - previous.Timestamp).TotalSeconds;
            if (seconds <= 0)
                continue;

            var distance = DistanceMeters(previous.Latitude, previous.Longitude, current.Latitude, current.Longitude);
            var speed = distance / seconds;
            current.SpeedMetersPerSecond = speed;
            maxSpeed = Math.Max(maxSpeed, speed);

            if (speed >= ImpossibleRunSpeed)
            {
                score += 5;
                impossibleSpeedSegments++;
            }
            else if (speed >= VerySuspiciousRunSpeed)
            {
                score += 3;
                highSpeedSegments++;
            }
            else if (speed >= SuspiciousRunSpeed)
            {
                score += 1;
                highSpeedSegments++;
            }
        }

        foreach (var point in points)
        {
            var activity = NormalizeActivity(point.ActivityType);
            var confidence = point.ActivityConfidence ?? 0;
            if (confidence < 50)
                continue;

            if (activity is "in_vehicle" or "on_bicycle" or "automotive" or "cycling" or "driving")
            {
                score += confidence >= 70 ? 5 : 3;
                transportSignals++;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        if (transportSignals >= 2)
            return new RunAntiCheatResult(false, score, "Phone activity repeatedly detected transport or bicycle movement.");

        if (impossibleSpeedSegments >= 2)
            return new RunAntiCheatResult(false, score, $"Impossible running speed detected several times. Max speed: {maxSpeed:F1} m/s.");

        if (score >= InvalidScore)
            return new RunAntiCheatResult(false, score, $"Suspicious run score is too high. Max speed: {maxSpeed:F1} m/s.");

        return new RunAntiCheatResult(true, score, $"Run passed anti-cheat. Max speed: {maxSpeed:F1} m/s.");
    }

    private static string NormalizeActivity(string? activity)
    {
        return string.IsNullOrWhiteSpace(activity)
            ? "unknown"
            : activity.Trim().ToLowerInvariant().Replace("-", "_").Replace(" ", "_");
    }

    private static double DistanceMeters(double lat1, double lon1, double lat2, double lon2)
    {
        const double earthRadiusMeters = 6371000d;
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);
        var rLat1 = ToRadians(lat1);
        var rLat2 = ToRadians(lat2);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                + Math.Cos(rLat1) * Math.Cos(rLat2)
                * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return earthRadiusMeters * c;
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180d;
}
