using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SmartAttendance.Api.Data;
using SmartAttendance.Api.DTOs;
using SmartAttendance.Api.Models;

namespace SmartAttendance.Api.Services;

public class AuthService
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public AuthService(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public async Task<(bool Success, string ErrorMessage, int StatusCode, WebLoginResponse? Data)> WebLoginAsync(WebLoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            return (false, "Username and password are required.", 400, null);

        var user = await _db.WebUsers.FirstOrDefaultAsync(u => u.Username == request.Username.Trim());
        if (user == null || !user.IsActive)
            return (false, "Invalid username or password.", 401, null);

        var now = DateTime.UtcNow;

        if (user.LockoutUntil.HasValue && user.LockoutUntil.Value > now)
        {
            var minsLeft = Math.Ceiling((user.LockoutUntil.Value - now).TotalMinutes);
            return (false, $"Account is locked due to multiple failed attempts. Try again in {minsLeft} minute(s).", 423, null);
        }

        if (user.LockoutUntil.HasValue && user.LockoutUntil.Value <= now)
        {
            user.FailedAttempts = 0;
            user.LockoutUntil = null;
        }

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            user.FailedAttempts++;
            if (user.FailedAttempts >= 5)
            {
                user.LockoutUntil = now.AddMinutes(10);
                await _db.SaveChangesAsync();
                return (false, "Account locked for 10 minutes after 5 failed login attempts.", 423, null);
            }

            await _db.SaveChangesAsync();
            return (false, "Invalid username or password.", 401, null);
        }

        user.FailedAttempts = 0;
        user.LockoutUntil = null;
        await _db.SaveChangesAsync();

        var token = GenerateWebJwtToken(user);

        return (true, string.Empty, 200, new WebLoginResponse
        {
            Token = token,
            Role = user.Role,
            FullName = user.FullName,
            WebUserId = user.WebUserId
        });
    }

    public async Task<(bool Success, string ErrorMessage, int StatusCode, EmployeeLoginResponse? Data)> EmployeeLoginAsync(EmployeeLoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.EmployeeId) || string.IsNullOrWhiteSpace(request.Password))
            return (false, "Employee ID and password are required.", 400, null);

        var emp = await _db.Employees.FirstOrDefaultAsync(e => e.EmployeeId == request.EmployeeId.Trim());
        if (emp == null || !emp.IsActive)
            return (false, "Invalid Employee ID or password.", 401, null);

        var now = DateTime.UtcNow;

        if (emp.LockoutUntil.HasValue && emp.LockoutUntil.Value > now)
        {
            var minsLeft = Math.Ceiling((emp.LockoutUntil.Value - now).TotalMinutes);
            return (false, $"Account is locked. Try again in {minsLeft} minute(s).", 423, null);
        }

        if (emp.LockoutUntil.HasValue && emp.LockoutUntil.Value <= now)
        {
            emp.FailedAttempts = 0;
            emp.LockoutUntil = null;
        }

        if (!BCrypt.Net.BCrypt.Verify(request.Password, emp.PasswordHash))
        {
            emp.FailedAttempts++;
            if (emp.FailedAttempts >= 5)
            {
                emp.LockoutUntil = now.AddMinutes(10);
                await _db.SaveChangesAsync();
                return (false, "Account locked for 10 minutes after 5 failed attempts.", 423, null);
            }
            await _db.SaveChangesAsync();
            return (false, "Invalid Employee ID or password.", 401, null);
        }

        emp.FailedAttempts = 0;
        emp.LockoutUntil = null;
        await _db.SaveChangesAsync();

        var openSession = await _db.Attendances
            .FirstOrDefaultAsync(a => a.EmployeeId == emp.EmployeeId && a.LogoutTime == null);

        var token = GenerateEmployeeJwtToken(emp);

        return (true, string.Empty, 200, new EmployeeLoginResponse
        {
            Token = token,
            EmployeeId = emp.EmployeeId,
            Name = emp.Name,
            OpenAttendanceId = openSession?.AttendanceId,
            OpenLoginTime = openSession?.LoginTime
        });
    }

    private string GenerateWebJwtToken(WebUser user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.WebUserId.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Role, user.Role)
        };

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private string GenerateEmployeeJwtToken(Employee emp)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, emp.EmployeeId),
            new Claim(ClaimTypes.Name, emp.Name),
            new Claim(ClaimTypes.Role, "EMPLOYEE")
        };

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(16),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
