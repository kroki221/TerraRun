using TerraRun.Api.DTO;
using TerraRun.Api.Models;
using TerraRun.Api.Services;
using Xunit;

namespace TerraRun.Api.UnitTests;

public class TournamentServiceTests
{
    [Fact]
    public async Task CreateAsync_ShouldCreateTournamentAndReturnJoinCode()
    {
        await using var db = TestDb.Create();
        var service = new TournamentService(db, new FakeGeoCellService());

        var joinCode = await service.CreateAsync(new TournamentCreateDto
        {
            Name = "Morning Run",
            StartTime = DateTime.UtcNow.AddHours(-1),
            EndTime = DateTime.UtcNow.AddHours(2)
        });

        Assert.Equal(6, joinCode.Length);
        Assert.Single(db.Tournaments);
        Assert.Equal(joinCode, db.Tournaments.Single().JoinCode);
    }

    [Fact]
    public async Task JoinAsync_ShouldReturnFalse_WhenCodeDoesNotExist()
    {
        await using var db = TestDb.Create();
        var service = new TournamentService(db, new FakeGeoCellService());

        var result = await service.JoinAsync(new JoinCodeDto { JoinCode = "ABC123", UserId = 1 });

        Assert.False(result.Ok);
    }

    [Fact]
    public async Task JoinAsync_ShouldAddUserTournament_WhenCodeExists()
    {
        await using var db = TestDb.Create();
        db.Tournaments.Add(new Tournament
        {
            Id = 1,
            Name = "City Run",
            JoinCode = "RUN123",
            StartTime = DateTime.UtcNow.AddHours(-1),
            EndTime = DateTime.UtcNow.AddHours(1)
        });
        await db.SaveChangesAsync();

        var service = new TournamentService(db, new FakeGeoCellService());
        var result = await service.JoinAsync(new JoinCodeDto { JoinCode = "run123", UserId = 7 });

        Assert.True(result.Ok);
        Assert.Single(db.UserTournaments);
        Assert.Equal(7, db.UserTournaments.Single().UserId);
    }

    [Fact]
    public async Task JoinAsync_ShouldReturnFalse_WhenUserAlreadyJoined()
    {
        await using var db = TestDb.Create();
        db.Tournaments.Add(new Tournament
        {
            Id = 1,
            Name = "City Run",
            JoinCode = "RUN123",
            StartTime = DateTime.UtcNow.AddHours(-1),
            EndTime = DateTime.UtcNow.AddHours(1)
        });
        db.UserTournaments.Add(new UserTournament { UserId = 7, TournamentId = 1 });
        await db.SaveChangesAsync();

        var service = new TournamentService(db, new FakeGeoCellService());
        var result = await service.JoinAsync(new JoinCodeDto { JoinCode = "RUN123", UserId = 7 });

        Assert.False(result.Ok);
        Assert.Single(db.UserTournaments);
    }

    [Fact]
    public async Task CaptureCellAsync_ShouldReturnNull_WhenUserIsNotParticipant()
    {
        await using var db = TestDb.Create();
        var service = new TournamentService(db, new FakeGeoCellService());

        var result = await service.CaptureCellAsync(1, 7, new RunDto { Latitude = 56.8, Longitude = 60.6 });

        Assert.Null(result);
    }

    [Fact]
    public async Task CaptureCellAsync_ShouldCreateTournamentCell_WhenUserIsParticipant()
    {
        await using var db = TestDb.Create();
        db.UserTournaments.Add(new UserTournament { UserId = 7, TournamentId = 1 });
        await db.SaveChangesAsync();

        var service = new TournamentService(db, new FakeGeoCellService());
        var result = await service.CaptureCellAsync(1, 7, new RunDto { Latitude = 56.8, Longitude = 60.6 });

        Assert.NotNull(result);
        Assert.Single(db.TournamentCells);
        Assert.Equal(7, db.TournamentCells.Single().OwnerUserId);
    }

    [Fact]
    public async Task GetLeaderboardAsync_ShouldOrderUsersByCapturedCells()
    {
        await using var db = TestDb.Create();
        db.Users.AddRange(
            new User { Id = 1, Username = "first", Email = "first@example.com", PasswordHash = "hash" },
            new User { Id = 2, Username = "second", Email = "second@example.com", PasswordHash = "hash" });
        db.TournamentCells.AddRange(
            new TournamentCell { TournamentId = 1, H3Index = "a", OwnerUserId = 2 },
            new TournamentCell { TournamentId = 1, H3Index = "b", OwnerUserId = 2 },
            new TournamentCell { TournamentId = 1, H3Index = "c", OwnerUserId = 1 });
        await db.SaveChangesAsync();

        var service = new TournamentService(db, new FakeGeoCellService());
        var leaderboard = await service.GetLeaderboardAsync(1);

        Assert.Equal(2, leaderboard.Count);
        Assert.Equal(2, leaderboard[0].UserId);
        Assert.Equal(1, leaderboard[0].Rank);
        Assert.Equal(2, leaderboard[0].CellsCount);
        Assert.Equal(1, leaderboard[1].UserId);
    }
}
