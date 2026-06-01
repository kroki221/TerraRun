using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TerraRun.Api.Data;
using TerraRun.Api.DTO;
using TerraRun.Api.Models;
using TerraRun.Api.Services;

namespace TerraRun.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GarminController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IGarminImportService _garminImportService;
    private readonly IGpxRouteParser _gpxRouteParser;
    private readonly GarminOptions _options;

    public GarminController(
        ApplicationDbContext context,
        IGarminImportService garminImportService,
        IGpxRouteParser gpxRouteParser,
        IOptions<GarminOptions> options)
    {
        _context = context;
        _garminImportService = garminImportService;
        _gpxRouteParser = gpxRouteParser;
        _options = options.Value;
    }

    [HttpGet("connect")]
    public IActionResult Connect([FromQuery] int userId)
    {
        if (userId <= 0)
            return BadRequest("Некорректный пользователь.");

        if (!_options.IsOAuthConfigured)
            return BadRequest("Garmin OAuth не настроен. Заполните секцию Garmin в appsettings.json.");

        var query = new Dictionary<string, string?>
        {
            ["response_type"] = "code",
            ["client_id"] = _options.ClientId,
            ["redirect_uri"] = _options.CallbackUrl,
            ["scope"] = _options.Scope,
            ["state"] = userId.ToString()
        };

        var url = _options.AuthorizationUrl + "?" + string.Join("&",
            query.Select(pair => $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value ?? string.Empty)}"));

        return Redirect(url);
    }

    [HttpGet("oauth-callback")]
    public async Task<IActionResult> OAuthCallback(
        [FromQuery] string? code,
        [FromQuery] string? state,
        [FromQuery] string? error,
        [FromServices] IGarminApiClient garminApiClient)
    {
        if (!string.IsNullOrWhiteSpace(error))
            return BadRequest($"Garmin отклонил авторизацию: {error}");

        if (string.IsNullOrWhiteSpace(code) || !int.TryParse(state, out var userId))
            return BadRequest("Garmin callback пришел без code или state.");

        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return NotFound("Пользователь не найден.");

        var tokenResponse = await garminApiClient.ExchangeCodeAsync(code);
        if (string.IsNullOrWhiteSpace(tokenResponse.AccessToken))
            return StatusCode(502, "Garmin не вернул access token.");

        var token = await _context.GarminTokens.FindAsync(userId);
        if (token == null)
        {
            token = new GarminToken { UserId = userId };
            _context.GarminTokens.Add(token);
        }

        token.AccessToken = tokenResponse.AccessToken;
        token.RefreshToken = tokenResponse.RefreshToken;
        token.ExpiresAt = DateTime.UtcNow.AddSeconds(Math.Max(tokenResponse.ExpiresIn, 3600));

        var garminUserId = await garminApiClient.GetGarminUserIdAsync(token.AccessToken);
        if (!string.IsNullOrWhiteSpace(garminUserId))
            user.GarminId = garminUserId;

        await _context.SaveChangesAsync();

        return Content(
            "<html><body><h2>Garmin подключен</h2><p>Можно вернуться в TerraRun.</p></body></html>",
            "text/html; charset=utf-8");
    }

    [HttpGet("status/{userId:int}")]
    public async Task<ActionResult<GarminStatusDto>> GetStatus(int userId)
    {
        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
            return NotFound("Пользователь не найден.");

        return Ok(new GarminStatusDto(!string.IsNullOrWhiteSpace(user.GarminId), user.GarminId));
    }

    [HttpPost("link-account")]
    public async Task<IActionResult> LinkAccount([FromBody] LinkGarminUserDto dto)
    {
        if (dto.CurrentUserId <= 0)
            return BadRequest("Некорректный пользователь.");

        if (string.IsNullOrWhiteSpace(dto.GarminUserId))
            return BadRequest("Garmin User ID не указан.");

        var user = await _context.Users.FindAsync(dto.CurrentUserId);
        if (user == null)
            return NotFound("Пользователь не найден.");

        var normalizedGarminUserId = dto.GarminUserId.Trim();
        var garminIdInUse = await _context.Users
            .AnyAsync(u => u.GarminId == normalizedGarminUserId && u.Id != dto.CurrentUserId);

        if (garminIdInUse)
            return BadRequest("Этот аккаунт Garmin уже привязан к другому пользователю.");

        user.GarminId = normalizedGarminUserId;
        await _context.SaveChangesAsync();

        return Ok(new { Message = $"Аккаунт Garmin успешно привязан к пользователю {user.Username}." });
    }

    [HttpDelete("link-account/{userId:int}")]
    public async Task<IActionResult> UnlinkAccount(int userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return NotFound("Пользователь не найден.");

        user.GarminId = null;

        var token = await _context.GarminTokens.FindAsync(userId);
        if (token != null)
            _context.GarminTokens.Remove(token);

        await _context.SaveChangesAsync();

        return Ok(new { Message = "Аккаунт Garmin успешно отвязан." });
    }

    [HttpPost("webhook")]
    public async Task<IActionResult> Webhook(
        [FromBody] GarminWebhookDto dto,
        [FromServices] IGarminApiClient garminApiClient)
    {
        var activities = dto.Activities
            .Concat(dto.ActivityDetails)
            .Where(IsRunningActivity)
            .ToList();

        if (activities.Count == 0)
            return Ok(new { Message = "Нет беговых активностей для импорта." });

        var imported = 0;
        foreach (var activity in activities)
        {
            var garminUserId = activity.GarminUserId ?? activity.UserId;
            if (string.IsNullOrWhiteSpace(garminUserId))
                continue;

            var user = await _context.Users.FirstOrDefaultAsync(u => u.GarminId == garminUserId);
            if (user == null)
                continue;

            var activityId = activity.ActivityId ?? activity.SummaryId;
            if (string.IsNullOrWhiteSpace(activityId))
                continue;

            try
            {
                var points = await garminApiClient.DownloadActivityRouteAsync(user.Id, activityId);
                if (points.Count == 0)
                    continue;

                await _garminImportService.ImportRouteAsync(new GarminImportRequestDto
                {
                    UserId = user.Id,
                    StartUtc = activity.StartTimeUtc == default ? null : activity.StartTimeUtc,
                    EndUtc = null,
                    Points = points
                });

                imported++;
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Ошибка при импорте маршрута Garmin activity {activityId}: {ex.Message}");
            }
        }

        return Ok(new { Message = $"Импортировано активностей: {imported}." });
    }

    [HttpPost("sync")]
    public async Task<IActionResult> SyncGarmin([FromBody] GarminImportRequestDto dto)
    {
        if (dto.Points == null || dto.Points.Count == 0)
            return BadRequest("Маршрут не содержит точек для импорта.");

        try
        {
            var result = await _garminImportService.ImportRouteAsync(dto);
            return Ok(new
            {
                Message = "Импорт прошел успешно",
                RunId = result.RunId,
                Points = result.PointsImported
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Ошибка при импорте маршрута: {ex.Message}");
        }
    }

    [HttpPost("upload-gpx")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> UploadGpx([FromForm] int userId, [FromForm] IFormFile file)
    {
        if (userId <= 0)
            return BadRequest("Invalid user.");

        if (file == null || file.Length == 0)
            return BadRequest("GPX file is empty.");

        if (!string.Equals(Path.GetExtension(file.FileName), ".gpx", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Only GPX files are supported.");

        var userExists = await _context.Users.AsNoTracking().AnyAsync(u => u.Id == userId);
        if (!userExists)
            return NotFound("User not found.");

        try
        {
            await using var stream = file.OpenReadStream();
            var points = await _gpxRouteParser.ParseAsync(stream, HttpContext.RequestAborted);

            if (points.Count == 0)
                return BadRequest("GPX file does not contain route points.");

            var result = await _garminImportService.ImportRouteAsync(new GarminImportRequestDto
            {
                UserId = userId,
                StartUtc = points.Min(p => p.TimestampUtc),
                EndUtc = points.Max(p => p.TimestampUtc),
                Points = points
            });

            return Ok(new
            {
                Message = "GPX import completed successfully.",
                RunId = result.RunId,
                Points = result.PointsImported
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"GPX import failed: {ex.Message}");
        }
    }

    private static bool IsRunningActivity(GarminActivity activity)
    {
        var type = activity.Type ?? activity.ActivityType;
        return string.Equals(type, "RUNNING", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(type, "RUN", StringComparison.OrdinalIgnoreCase);
    }
}
