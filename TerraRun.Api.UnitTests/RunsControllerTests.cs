using Microsoft.AspNetCore.Mvc;
using TerraRun.Api.Controllers;
using TerraRun.Api.DTO;
using TerraRun.Api.Models;
using TerraRun.Api.Services;
using Xunit;

namespace TerraRun.Api.UnitTests;

public class RunsControllerTests
{
    [Fact]
    public async Task StartRun_ShouldCreateRunAndReturnId()
    {
        await using var db = TestDb.Create();
        var controller = CreateController(db);

        var response = await controller.StartRun(5);

        var ok = Assert.IsType<OkObjectResult>(response);
        var dto = Assert.IsType<RunResponseDto>(ok.Value);
        Assert.True(dto.Id > 0);
        Assert.Single(db.Runs);
    }

    [Fact]
    public async Task StopRun_ShouldReturnNotFound_WhenRunDoesNotExist()
    {
        await using var db = TestDb.Create();
        var controller = CreateController(db);

        var response = await controller.StopRun(999);

        Assert.IsType<NotFoundResult>(response);
    }

    [Fact]
    public async Task AddPoint_ShouldCreateRunPoint()
    {
        await using var db = TestDb.Create();
        var controller = CreateController(db);

        var response = await controller.AddPoint(3, new RunDto { Latitude = 56.8, Longitude = 60.6 });

        Assert.IsType<OkResult>(response);
        Assert.Single(db.RunPoints);
        Assert.Equal(3, db.RunPoints.Single().RunId);
    }

    [Fact]
    public async Task CapturePoint_ShouldReturnNotFound_WhenRunDoesNotExist()
    {
        await using var db = TestDb.Create();
        var controller = CreateController(db);

        var response = await controller.CapturePoint(999, new RunDto { Latitude = 56.8, Longitude = 60.6 });

        var notFound = Assert.IsType<NotFoundObjectResult>(response);
        Assert.Equal("Run not found", notFound.Value);
    }

    [Fact]
    public async Task GetStats_ShouldReturnCapturedCellsCountAndArea()
    {
        await using var db = TestDb.Create();
        db.CapturedCells.AddRange(
            new CapturedCell { H3Index = "a", OwnerUserId = 5 },
            new CapturedCell { H3Index = "b", OwnerUserId = 5 },
            new CapturedCell { H3Index = "c", OwnerUserId = 7 });
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        var response = await controller.GetStats(5);

        var ok = Assert.IsType<OkObjectResult>(response);
        var cellsCount = ok.Value!.GetType().GetProperty("CellsCount")!.GetValue(ok.Value);
        var totalArea = ok.Value.GetType().GetProperty("TotalAreaMeters")!.GetValue(ok.Value);

        Assert.Equal(2, cellsCount);
        Assert.Equal(614.18d, totalArea);
    }

    [Fact]
    public async Task StopRun_ShouldApplyPendingClaims_WhenRunIsValid()
    {
        await using var db = TestDb.Create();
        var run = new Run { UserId = 5, Start = DateTime.UtcNow.AddMinutes(-5), Status = "Active" };
        db.Runs.Add(run);
        await db.SaveChangesAsync();

        db.RunPoints.AddRange(
            new RunPoint { RunId = run.Id, Latitude = 56.8, Longitude = 60.6, Timestamp = DateTime.UtcNow.AddSeconds(-20), ActivityType = "running", ActivityConfidence = 80 },
            new RunPoint { RunId = run.Id, Latitude = 56.8001, Longitude = 60.6001, Timestamp = DateTime.UtcNow.AddSeconds(-10), ActivityType = "running", ActivityConfidence = 80 });
        db.RunCellClaims.Add(new RunCellClaim { RunId = run.Id, H3Index = "cell-a", OwnerUserId = 5, CapturedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        var response = await controller.StopRun(run.Id);

        Assert.IsType<OkObjectResult>(response);
        Assert.Single(db.CapturedCells);
        Assert.Empty(db.RunCellClaims);
        Assert.Equal("Completed", db.Runs.Single().Status);
    }

    [Fact]
    public async Task StopRun_ShouldDeleteRunAndClaims_WhenTransportIsDetected()
    {
        await using var db = TestDb.Create();
        var run = new Run { UserId = 5, Start = DateTime.UtcNow.AddMinutes(-5), Status = "Active" };
        db.Runs.Add(run);
        await db.SaveChangesAsync();

        db.RunPoints.AddRange(
            new RunPoint { RunId = run.Id, Latitude = 56.8, Longitude = 60.6, Timestamp = DateTime.UtcNow.AddSeconds(-30), ActivityType = "in_vehicle", ActivityConfidence = 90 },
            new RunPoint { RunId = run.Id, Latitude = 56.81, Longitude = 60.61, Timestamp = DateTime.UtcNow.AddSeconds(-20), ActivityType = "in_vehicle", ActivityConfidence = 90 },
            new RunPoint { RunId = run.Id, Latitude = 56.82, Longitude = 60.62, Timestamp = DateTime.UtcNow.AddSeconds(-10), ActivityType = "in_vehicle", ActivityConfidence = 90 });
        db.RunCellClaims.Add(new RunCellClaim { RunId = run.Id, H3Index = "cell-a", OwnerUserId = 5, CapturedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        var response = await controller.StopRun(run.Id);

        Assert.IsType<BadRequestObjectResult>(response);
        Assert.Empty(db.Runs);
        Assert.Empty(db.RunPoints);
        Assert.Empty(db.RunCellClaims);
        Assert.Empty(db.CapturedCells);
    }

    [Fact]
    public async Task GetPendingCells_ShouldReturnRunClaimsWithBoundaries()
    {
        await using var db = TestDb.Create();
        var run = new Run { UserId = 5, Start = DateTime.UtcNow.AddMinutes(-1), Status = "Active" };
        db.Runs.Add(run);
        await db.SaveChangesAsync();

        db.RunCellClaims.Add(new RunCellClaim
        {
            RunId = run.Id,
            H3Index = "cell-a",
            OwnerUserId = 5,
            CapturedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        var response = await controller.GetPendingCells(run.Id);

        var ok = Assert.IsType<OkObjectResult>(response);
        var items = Assert.IsAssignableFrom<IEnumerable<object>>(ok.Value);
        Assert.Single(items);
    }

    private static RunsController CreateController(TerraRun.Api.Data.ApplicationDbContext db)
    {
        return new RunsController(db, new FakeGeoCellService(), new RunAntiCheatService(db));
    }
}
