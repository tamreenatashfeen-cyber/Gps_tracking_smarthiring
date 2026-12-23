using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartAttendance.Api.Data;
using SmartAttendance.Api.DTOs;
using SmartAttendance.Api.Services;

namespace SmartAttendance.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;
    private readonly AppDbContext _db;

    public AuthController(AuthService authService, AppDbContext db)
    {
        _authService = authService;
        _db = db;
    }

    [HttpPost("web-login")]
    public async Task<IActionResult> WebLogin([FromBody] WebLoginRequest request)
    {
        var result = await _authService.WebLoginAsync(request);
        if (!result.Success)
            return StatusCode(result.StatusCode, new { message = result.ErrorMessage });

        return Ok(result.Data);
    }

    [HttpPost("employee-login")]
    public async Task<IActionResult> EmployeeLogin([FromBody] EmployeeLoginRequest request)
    {
        var result = await _authService.EmployeeLoginAsync(request);
        if (!result.Success)
            return StatusCode(result.StatusCode, new { message = result.ErrorMessage });

        return Ok(result.Data);
    }

    [HttpPost("init-seed-passwords")]
    public async Task<IActionResult> InitSeedPasswords()
    {
        var admin = await _db.WebUsers.FirstOrDefaultAsync(u => u.Username == "admin01");
        var hr = await _db.WebUsers.FirstOrDefaultAsync(u => u.Username == "hr01");

        if (admin != null) admin.PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123");
        if (hr != null) hr.PasswordHash = BCrypt.Net.BCrypt.HashPassword("Hr@123");

        await _db.SaveChangesAsync();
        return Ok(new { message = "Seed passwords set: admin01 -> Admin@123, hr01 -> Hr@123" });
    }
}
