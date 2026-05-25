using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TerraRun.Api.Data;
using TerraRun.Api.DTO;
using TerraRun.Api.Models;
using TerraRun.Api.Services;

namespace TerraRun.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IPasswordHasher _passwordHasher;

    public AuthController(ApplicationDbContext context, IPasswordHasher passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        var username = dto.Username.Trim();
        var email = dto.Email.Trim();

        if (string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(dto.Password))
        {
            return BadRequest("Заполните имя пользователя, email и пароль.");
        }

        if (dto.Password.Length < 8)
            return BadRequest("Пароль должен содержать минимум 8 символов.");

        if (await _context.Users.AnyAsync(u => u.Email == email))
            return BadRequest("Пользователь с таким email уже существует.");

        if (await _context.Users.AnyAsync(u => u.Username == username))
            return BadRequest("Пользователь с таким логином уже существует.");

        var user = new User
        {
            Username = username,
            Email = email,
            PasswordHash = _passwordHasher.Hash(dto.Password),
            Experience = 0
        };

        _context.Add(user);
        await _context.SaveChangesAsync();

        return Ok(ToResponse(user));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var username = request.Username.Trim();
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);

        if (user == null || !IsPasswordValid(user, request.Password))
            return Unauthorized("Неверное имя пользователя или пароль.");

        if (!_passwordHasher.IsHash(user.PasswordHash))
        {
            user.PasswordHash = _passwordHasher.Hash(request.Password);
            await _context.SaveChangesAsync();
        }

        return Ok(ToResponse(user));
    }

    private bool IsPasswordValid(User user, string password)
    {
        if (_passwordHasher.IsHash(user.PasswordHash))
            return _passwordHasher.Verify(password, user.PasswordHash);

        return user.PasswordHash == password;
    }

    private static object ToResponse(User user)
    {
        return new { user.Id, user.Username, user.Email };
    }

    public record LoginRequest(string Username, string Password);
}
