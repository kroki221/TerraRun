using TerraRun.Api.DTO;
using TerraRun.Api.Models;
using TerraRun.Api.Services;
using Xunit;

namespace TerraRun.Api.UnitTests;

public class GarminImportServiceTests
{
    [Fact]
    public async Task ImportRouteAsync_ShouldThrow_WhenUserIdIsInvalid()
    {
        await using var db = TestDb.Create();
        var service = new GarminImportService(db, new FakeGeoCellService());

        await Assert.ThrowsAsync<ArgumentException>(() => service.ImportRouteAsync(new GarminImportRequestDto
        {
            UserId = 0,
            Points = [ValidPoint(DateTime.UtcNow)]
        }));
    }

    [Fact]
    public async Task ImportRouteAsync_ShouldThrow_WhenPointsAreEmpty()
    {
        await using var db = TestDb.Create();
        var service = new GarminImportService(db, new FakeGeoCellService());

        await Assert.ThrowsAsync<ArgumentException>(() => service.ImportRouteAsync(new GarminImportRequestDto
        {
            UserId = 1,
            Points = []
        }));
    }

    [Fact]
    public async Task ImportRouteAsync_ShouldCreateRunPointsAndCapturedCells()
    {
        await using var db = TestDb.Create();
        db.Users.Add(new User { Id = 1, Username = "runner", Email = "runner@example.com", PasswordHash = "hash" });
        await db.SaveChangesAsync();

        var service = new GarminImportService(db, new FakeGeoCellService());
        var result = await service.ImportRouteAsync(new GarminImportRequestDto
        {
            UserId = 1,
            Points =
            [
                ValidPoint(DateTime.UtcNow.AddMinutes(2), 56.801, 60.601),
                ValidPoint(DateTime.UtcNow.AddMinutes(1), 56.800, 60.600),
                ValidPoint(DateTime.UtcNow.AddMinutes(3), 56.802, 60.602)
            ]
        });

        Assert.Equal(3, result.PointsImported);
        Assert.Single(db.Runs);
        Assert.Equal(3, db.RunPoints.Count());
        Assert.Equal(3, db.CapturedCells.Count());
    }

    [Fact]
    public async Task ImportRouteAsync_ShouldIgnoreInvalidCoordinates()
    {
        await using var db = TestDb.Create();
        db.Users.Add(new User { Id = 1, Username = "runner", Email = "runner@example.com", PasswordHash = "hash" });
        await db.SaveChangesAsync();

        var service = new GarminImportService(db, new FakeGeoCellService());
        var result = await service.ImportRouteAsync(new GarminImportRequestDto
        {
            UserId = 1,
            Points =
            [
                ValidPoint(DateTime.UtcNow, 56.8, 60.6),
                ValidPoint(DateTime.UtcNow, 120.0, 60.6)
            ]
        });

        Assert.Equal(1, result.PointsImported);
        Assert.Single(db.RunPoints);
        Assert.Single(db.CapturedCells);
    }

    [Fact]
    public async Task ImportRouteAsync_ShouldUpdateActiveTournamentCells()
    {
        await using var db = TestDb.Create();
        db.Users.Add(new User { Id = 1, Username = "runner", Email = "runner@example.com", PasswordHash = "hash" });
        db.Tournaments.Add(new Tournament
        {
            Id = 10,
            Name = "Active",
            JoinCode = "ACTIVE",
            StartTime = DateTime.UtcNow.AddHours(-1),
            EndTime = DateTime.UtcNow.AddHours(1)
        });
        db.UserTournaments.Add(new UserTournament { UserId = 1, TournamentId = 10 });
        await db.SaveChangesAsync();

        var service = new GarminImportService(db, new FakeGeoCellService());
        await service.ImportRouteAsync(new GarminImportRequestDto
        {
            UserId = 1,
            Points = [ValidPoint(DateTime.UtcNow, 56.8, 60.6)]
        });

        Assert.Single(db.TournamentCells);
        Assert.Equal(10, db.TournamentCells.Single().TournamentId);
        Assert.Equal(1, db.TournamentCells.Single().OwnerUserId);
    }

    private static GarminRoutePointDto ValidPoint(DateTime timestamp, double latitude = 56.8, double longitude = 60.6)
    {
        return new GarminRoutePointDto
        {
            TimestampUtc = timestamp,
            Latitude = latitude,
            Longitude = longitude
        };
    }
}
