using Microsoft.EntityFrameworkCore;
using TerraRun.Api.Data;
using TerraRun.Api.DTO;
using TerraRun.Api.Models;

namespace TerraRun.Api.Services;

public interface ITournamentService

{

    Task<string> CreateAsync(TournamentCreateDto dto);

    Task<(bool Ok, string Message)> JoinAsync(JoinCodeDto dto);

    Task<List<TournamentListItemDto>> GetMyAsync(int userId);

    Task<CapturedCellDto?> CaptureCellAsync(int tournamentId, int userId, RunDto dto);

    Task<List<CapturedCellDto>> GetTournamentCellsAsync(int tournamentId);

    Task<List<LeaderboardEntryDto>> GetLeaderboardAsync(int tournamentId);

}

public class TournamentService : ITournamentService
{
    private readonly ApplicationDbContext _context;
    private readonly IGeoCellService _geoCellService;

    public TournamentService(ApplicationDbContext context, IGeoCellService geoCellService)
    {
        _context = context;
        _geoCellService = geoCellService;
    }

    public async Task<string> CreateAsync(TournamentCreateDto dto)
    {
        var joinCode = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var tournament = new Tournament
        {
            Name = dto.Name,
            StartTime = dto.StartTime.ToUniversalTime(),
            EndTime = dto.EndTime.ToUniversalTime(),
            JoinCode = joinCode
        };

        _context.Tournaments.Add(tournament);
        await _context.SaveChangesAsync();
        return joinCode;
    }

    public async Task<(bool Ok, string Message)> JoinAsync(JoinCodeDto dto)
    {
        var tournament = await _context.Tournaments
            .FirstOrDefaultAsync(t => t.JoinCode == dto.JoinCode.ToUpperInvariant());
        if (tournament is null)
            return (false, "Турнир с таким кодом не найден");

        if (DateTime.UtcNow > tournament.EndTime.ToUniversalTime())
            return (false, "Этот турнир уже завершен");

        var alreadyJoined = await _context.UserTournaments
            .AnyAsync(ut => ut.UserId == dto.UserId && ut.TournamentId == tournament.Id);
        if (alreadyJoined)
            return (false, "Вы уже участвуете в этом турнире");

        _context.UserTournaments.Add(new UserTournament
        {
            UserId = dto.UserId,
            TournamentId = tournament.Id
        });

        await _context.SaveChangesAsync();
        return (true, $"Успешно! Вы вступили в турнир: {tournament.Name}");
    }

    public async Task<List<TournamentListItemDto>> GetMyAsync(int userId)
    {
        return await _context.UserTournaments
            .Where(p => p.UserId == userId)
            .Include(p => p.Tournament)
            .Select(p => new TournamentListItemDto
            {
                Id = p.Tournament.Id,
                Name = p.Tournament.Name,
                StartTime = p.Tournament.StartTime,
                EndTime = p.Tournament.EndTime,
                JoinCode = p.Tournament.JoinCode,
                IsActive = DateTime.UtcNow >= p.Tournament.StartTime &&
                           DateTime.UtcNow <= p.Tournament.EndTime
            })
            .ToListAsync();
    }

    public async Task<CapturedCellDto?> CaptureCellAsync(int tournamentId, int userId, RunDto dto)
    {
        var isParticipant = await _context.UserTournaments
            .AnyAsync(ut => ut.TournamentId == tournamentId && ut.UserId == userId);
        
        if (!isParticipant) return null;

        var cellId = _geoCellService.GetCellIndex(dto.Latitude, dto.Longitude);
        
        var existingCell = await _context.TournamentCells
            .FirstOrDefaultAsync(tc => tc.TournamentId == tournamentId && tc.H3Index == cellId);

        if (existingCell == null)
        {
            _context.TournamentCells.Add(new TournamentCell
            {
                TournamentId = tournamentId,
                H3Index = cellId,
                OwnerUserId = userId,
                CapturedAt = DateTime.UtcNow
            });
        }
        else if (existingCell.OwnerUserId != userId)
        {
            existingCell.OwnerUserId = userId;
            existingCell.CapturedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        return new CapturedCellDto
        {
            CellId = cellId,
            OwnerUserId = userId,
            Boundary = _geoCellService.GetBoundary(cellId)
        };
    }

    public async Task<List<CapturedCellDto>> GetTournamentCellsAsync(int tournamentId)
    {
        return await _context.TournamentCells
            .Where(tc => tc.TournamentId == tournamentId)
            .Select(tc => new CapturedCellDto
            {
                CellId = tc.H3Index,
                OwnerUserId = tc.OwnerUserId,
                Boundary = _geoCellService.GetBoundary(tc.H3Index)
            })
            .ToListAsync();
    }

    public async Task<List<LeaderboardEntryDto>> GetLeaderboardAsync(int tournamentId)
    {
        var stats = await _context.TournamentCells
            .Where(tc => tc.TournamentId == tournamentId)
            .GroupBy(tc => tc.OwnerUserId)
            .Select(g => new
            {
                UserId = g.Key,
                CellsCount = g.Count()
            })
            .ToListAsync();
        
        var userIds = stats.Select(s => s.UserId).ToList();
        var users = await _context.Users
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Username);

        return stats
            .OrderByDescending(x => x.CellsCount)
            .Select((x, idx) => new LeaderboardEntryDto
            {
                Rank = idx + 1,
                UserId = x.UserId,
                UserName = users.GetValueOrDefault(x.UserId, "Unknown"),
                CellsCount = x.CellsCount
            })
            .ToList();
    }
}