using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TerraRun.Api.Data;
using TerraRun.Api.DTO;
using TerraRun.Api.Services;

namespace TerraRun.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GarminController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IGarminImportService _garminImportService;

    public GarminController(ApplicationDbContext context, IGarminImportService garminImportService)
    {
        _context = context;
        _garminImportService = garminImportService;
    }

    [HttpPost("link-account")]
    public async Task<IActionResult> LinkAccount([FromBody] LinkGarminUserDto dto)
    {
        var user = await _context.Users.FindAsync(dto.CurrentUserId);
        if (user == null)
            return NotFound("Нет такого пользователя");
        if (await _context.Users
                .AnyAsync(u => u.GarminId == dto.GarminUserId && u.Id != dto.CurrentUserId))
            return BadRequest("Этот аккаунт Garmin уже привязан к другому пользователю.");
        
        user.GarminId = dto.GarminUserId;
        await _context.SaveChangesAsync();
        
        return Ok(new { Message = $"Аккаунт Garmin успешно привязан к пользователю {user.Username}!" });
    }

    [HttpPost("webhook")]
    public async Task<IActionResult> Webhook([FromBody] GarminWebhookDto dto)
    {
        if (dto == null || !dto.Activities.Any())
            return BadRequest("Пусто");

        foreach (var activity in dto.Activities)
        {
            if (activity.Type.ToUpperInvariant() == "RUNNING")
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.GarminId == activity.GarminUserId);
                if (user == null)
                    continue;
                
            }
        }

        return Ok();
    }
    

    [HttpPost("sync")]
    public async Task<IActionResult> SyncGarmin([FromBody] GarminImportRequestDto dto)
    {
        if (dto.Points == null || !dto.Points.Any())
        {
            return BadRequest("Маршрут не сдрдержит точек для импорта");
        }

        try
        {
            var result = await _garminImportService.ImportRouteAsync(dto);
            return Ok(new
            {
                message = "Импорт прошел успешно",
                RunId = result.RunId,
                Points = result.PointsImported
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Ошибка при импорте маршрута: {ex.Message}");
        }
    }
}
