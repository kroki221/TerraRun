using Microsoft.AspNetCore.Mvc;
using TerraRun.Api.Controllers;
using TerraRun.Api.DTO;
using TerraRun.Api.Models;
using Xunit;

namespace TerraRun.Api.UnitTests;

public class RunsControllerTests
{
    [Fact]
    public async Task StartRun_ShouldCreateRunAndReturnId()
    {
        await using var db = TestDb.Create();
        var controller = new RunsController(db, new FakeGeoCellService());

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
        var controller = new RunsController(db, new FakeGeoCellService());

        var response = await controller.StopRun(999);

        Assert.IsType<NotFoundResult>(response);
    }

    [Fact]
    public async Task AddPoint_ShouldCreateRunPoint()
    {
        await using var db = TestDb.Create();
        var controller = new RunsController(db, new FakeGeoCellService());

        var response = await controller.AddPoint(3, new RunDto { Latitude = 56.8, Longitude = 60.6 });

        Assert.IsType<OkResult>(response);
        Assert.Single(db.RunPoints);
        Assert.Equal(3, db.RunPoints.Single().RunId);
    }

    [Fact]
    public async Task CapturePoint_ShouldReturnNotFound_WhenRunDoesNotExist()
    {
        await using var db = TestDb.Create();
        var controller = new RunsController(db, new FakeGeoCellService());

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

        var controller = new RunsController(db, new FakeGeoCellService());
        var response = await controller.GetStats(5);

        var ok = Assert.IsType<OkObjectResult>(response);
        var cellsCount = ok.Value!.GetType().GetProperty("CellsCount")!.GetValue(ok.Value);
        var totalArea = ok.Value.GetType().GetProperty("TotalAreaMeters")!.GetValue(ok.Value);

        Assert.Equal(2, cellsCount);
        Assert.Equal(614.18d, totalArea);
    }
}
