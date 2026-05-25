using Microsoft.EntityFrameworkCore;
using TerraRun.Api.Data;
using TerraRun.Api.DTO;
using TerraRun.Api.Models;

namespace TerraRun.Api.Services;

public interface IGarminImportService
{
    Task<GarminImportResultDto> ImportRouteAsync(GarminImportRequestDto dto);
}

public class GarminImportService : IGarminImportService
{
    private readonly ApplicationDbContext _context;
    private readonly IGeoCellService _geoCellService;

    public GarminImportService(ApplicationDbContext context, IGeoCellService geoCellService)
    {
        _context = context;
        _geoCellService = geoCellService;
    }

    public async Task<GarminImportResultDto> ImportRouteAsync(GarminImportRequestDto dto)
    {
        if (dto.UserId <= 0)
            throw new ArgumentException("Некорректный пользователь.", nameof(dto));

        if (dto.Points == null || dto.Points.Count == 0)
            throw new ArgumentException("Маршрут не содержит точек для импорта.", nameof(dto));

        var userExists = await _context.Users.AnyAsync(u => u.Id == dto.UserId);
        if (!userExists)
            throw new InvalidOperationException("Пользователь не найден.");

        var orderedPoints = dto.Points
            .Where(p => p.Latitude is >= -90 and <= 90 && p.Longitude is >= -180 and <= 180)
            .OrderBy(p => p.TimestampUtc)
            .ToList();

        if (orderedPoints.Count == 0)
            throw new ArgumentException("Маршрут не содержит корректных GPS-точек.", nameof(dto));

        var startUtc = dto.StartUtc ?? orderedPoints[0].TimestampUtc;
        var endUtc = dto.EndUtc ?? orderedPoints[^1].TimestampUtc;

        var run = new Run
        {
            UserId = dto.UserId,
            Start = startUtc,
            End = endUtc
        };

        _context.Runs.Add(run);
        await _context.SaveChangesAsync();

        _context.RunPoints.AddRange(orderedPoints.Select(point => new RunPoint
        {
            RunId = run.Id,
            Latitude = point.Latitude,
            Longitude = point.Longitude,
            Timestamp = point.TimestampUtc
        }));

        var uniqueH3Indices = orderedPoints
            .Select(p => _geoCellService.GetCellIndex(p.Latitude, p.Longitude, 10))
            .Distinct()
            .ToList();

        foreach (var cellId in uniqueH3Indices)
        {
            var globalCell = await _context.CapturedCells.FindAsync(cellId);

            if (globalCell == null)
            {
                _context.CapturedCells.Add(new CapturedCell
                {
                    H3Index = cellId,
                    OwnerUserId = dto.UserId,
                    CapturedAt = DateTime.UtcNow
                });
            }
            else
            {
                globalCell.OwnerUserId = dto.UserId;
                globalCell.CapturedAt = DateTime.UtcNow;
            }
        }

        var now = DateTime.UtcNow;
        var activeTournaments = await _context.UserTournaments
            .Include(ut => ut.Tournament)
            .Where(ut => ut.UserId == dto.UserId &&
                         now >= ut.Tournament.StartTime &&
                         now <= ut.Tournament.EndTime)
            .Select(ut => ut.TournamentId)
            .ToListAsync();

        foreach (var tId in activeTournaments)
        {
            foreach (var cellId in uniqueH3Indices)
            {
                var existingCell = await _context.TournamentCells
                    .FirstOrDefaultAsync(tc => tc.TournamentId == tId && tc.H3Index == cellId);

                if (existingCell == null)
                {
                    _context.TournamentCells.Add(new TournamentCell
                    {
                        TournamentId = tId,
                        H3Index = cellId,
                        OwnerUserId = dto.UserId,
                        CapturedAt = now
                    });
                }
                else if (existingCell.OwnerUserId != dto.UserId)
                {
                    existingCell.OwnerUserId = dto.UserId;
                    existingCell.CapturedAt = now;
                }
            }
        }
        await _context.SaveChangesAsync();
        
        return new GarminImportResultDto(run.Id, orderedPoints.Count);
    }
}
