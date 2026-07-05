using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TerraRun.Api.Data;
using TerraRun.Api.DTO;
using TerraRun.Api.Models;
using TerraRun.Api.Services;

namespace TerraRun.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RunsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IGeoCellService _geoCellService;
    private readonly IRunAntiCheatService _antiCheatService;

    public RunsController(
        ApplicationDbContext context,
        IGeoCellService geoCellService,
        IRunAntiCheatService antiCheatService)
    {
        _context = context;
        _geoCellService = geoCellService;
        _antiCheatService = antiCheatService;
    }

    [HttpPost("start")]
    public async Task<IActionResult> StartRun([FromBody] int userId)
    {
        var run = new Run { UserId = userId, Start = DateTime.UtcNow, Status = "Active" };
        _context.Add(run);
        await _context.SaveChangesAsync();
        return Ok(new RunResponseDto(run.Id));
    }

    [HttpPost("{runId}/stop")]
    public async Task<IActionResult> StopRun(int runId)
    {
        var run = await _context.Runs.FindAsync(runId);
        if (run == null) return NotFound();

        run.End = DateTime.UtcNow;

        var cancellationToken = HttpContext?.RequestAborted ?? CancellationToken.None;
        var antiCheat = await _antiCheatService.AnalyzeAsync(runId, cancellationToken);
        run.AntiCheatScore = antiCheat.Score;
        run.InvalidReason = antiCheat.IsValid ? null : antiCheat.Reason;

        if (!antiCheat.IsValid)
        {
            var points = await _context.RunPoints.Where(p => p.RunId == runId).ToListAsync();
            var claims = await _context.RunCellClaims.Where(c => c.RunId == runId).ToListAsync();

            _context.RunPoints.RemoveRange(points);
            _context.RunCellClaims.RemoveRange(claims);
            _context.Runs.Remove(run);
            await _context.SaveChangesAsync();

            return BadRequest(new
            {
                Message = "Run rejected by anti-cheat and removed.",
                antiCheat.Score,
                antiCheat.Reason
            });
        }

        run.Status = "Completed";
        await ApplyRunCellClaims(run);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            Message = "Run completed.",
            antiCheat.Score,
            antiCheat.Reason
        });
    }

    [HttpPost("{runId}/point")]
    public async Task<IActionResult> AddPoint(int runId, [FromBody] RunDto dto)
    {
        var point = CreateRunPoint(runId, dto);
        _context.RunPoints.Add(point);
        await _context.SaveChangesAsync();
        return Ok();
    }

    [HttpPost("{runId}/capture")]
    public async Task<IActionResult> CapturePoint(int runId, [FromBody] RunDto dto)
    {
        var run = await _context.Runs.FindAsync(runId);
        if (run == null) return NotFound("Run not found");
        if (run.Status != "Active") return BadRequest("Run is not active");

        var h3IndexString = _geoCellService.GetCellIndex(dto.Latitude, dto.Longitude);
        var boundary = _geoCellService.GetBoundary(h3IndexString);

        _context.RunPoints.Add(CreateRunPoint(runId, dto));

        var alreadyClaimed = await _context.RunCellClaims
            .AnyAsync(c => c.RunId == runId && c.H3Index == h3IndexString);

        if (!alreadyClaimed)
        {
            _context.RunCellClaims.Add(new RunCellClaim
            {
                RunId = runId,
                H3Index = h3IndexString,
                OwnerUserId = run.UserId,
                CapturedAt = DateTime.UtcNow
            });
        }

        await _context.SaveChangesAsync();
        return Ok(new { CellId = h3IndexString, OwnerUserId = run.UserId, Boundary = boundary, Pending = true });
    }

    [HttpGet("captured-cells")]
    public async Task<IActionResult> GetAllCells()
    {
        var cellsFromDb = await _context.CapturedCells
            .Select(c => new { c.H3Index, c.OwnerUserId })
            .ToListAsync();

        var result = cellsFromDb.Select(c => new
        {
            CellId = c.H3Index,
            c.OwnerUserId,
            Boundary = _geoCellService.GetBoundary(c.H3Index)
        }).ToList();

        return Ok(result);
    }

    [HttpGet("{runId}/pending-cells")]
    public async Task<IActionResult> GetPendingCells(int runId)
    {
        var run = await _context.Runs.AsNoTracking().FirstOrDefaultAsync(r => r.Id == runId);
        if (run == null) return NotFound("Run not found");

        var claims = await _context.RunCellClaims
            .Where(c => c.RunId == runId)
            .Select(c => new { c.H3Index, c.OwnerUserId })
            .ToListAsync();

        var result = claims.Select(c => new
        {
            CellId = c.H3Index,
            c.OwnerUserId,
            Boundary = _geoCellService.GetBoundary(c.H3Index)
        }).ToList();

        return Ok(result);
    }

    [HttpGet("stats/{userId}")]
    public async Task<IActionResult> GetStats(int userId)
    {
        var cellsCount = await _context.CapturedCells
            .CountAsync(c => c.OwnerUserId == userId);
        const double areaCell = 307.09d;
        var totalArea = areaCell * cellsCount;
        return Ok(new
        {
            CellsCount = cellsCount,
            TotalAreaMeters = totalArea
        });
    }

    private static RunPoint CreateRunPoint(int runId, RunDto dto)
    {
        return new RunPoint
        {
            RunId = runId,
            Latitude = dto.Latitude,
            Longitude = dto.Longitude,
            Timestamp = DateTime.UtcNow,
            AccuracyMeters = dto.AccuracyMeters,
            ActivityType = dto.ActivityType,
            ActivityConfidence = dto.ActivityConfidence
        };
    }

    private async Task ApplyRunCellClaims(Run run)
    {
        var claims = await _context.RunCellClaims
            .Where(c => c.RunId == run.Id)
            .ToListAsync();

        foreach (var claim in claims)
        {
            var cell = await _context.CapturedCells.FindAsync(claim.H3Index);
            if (cell == null)
            {
                _context.CapturedCells.Add(new CapturedCell
                {
                    H3Index = claim.H3Index,
                    OwnerUserId = run.UserId,
                    CapturedAt = DateTime.UtcNow
                });
            }
            else
            {
                cell.OwnerUserId = run.UserId;
                cell.CapturedAt = DateTime.UtcNow;
            }
        }

        _context.RunCellClaims.RemoveRange(claims);
    }
}
