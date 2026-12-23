using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartAttendance.Api.Data;
using SmartAttendance.Api.Models;

namespace SmartAttendance.Api.Controllers;

[ApiController]
[Route("api/attendance")]
[Authorize(Roles = "EMPLOYEE")]
public class AttendanceController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public AttendanceController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    [HttpPost("login")]
    public async Task<IActionResult> MarkLogin(
        [FromForm] IFormFile Photo,
        [FromForm] decimal Latitude,
        [FromForm] decimal Longitude,
        [FromForm] string CapturedAt,
        [FromForm] string ClientRecordId)
    {
        try
        {
            var empId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var clientGuid = Guid.TryParse(ClientRecordId, out var g) ? g : Guid.NewGuid();
            var capturedTime = DateTime.TryParse(CapturedAt, null, System.Globalization.DateTimeStyles.RoundtripKind, out var dt)
                ? dt.ToUniversalTime()
                : DateTime.UtcNow;

            var existingCapture = await _db.CapturedImages.FirstOrDefaultAsync(c => c.ClientRecordId == clientGuid);
            if (existingCapture != null)
                return Ok(new { attendanceId = existingCapture.AttendanceId, message = "Already recorded." });

            var openSession = await _db.Attendances.FirstOrDefaultAsync(a => a.EmployeeId == empId && a.LogoutTime == null);
            if (openSession != null)
                return Ok(new { attendanceId = openSession.AttendanceId, loginTime = openSession.LoginTime });

            var attendance = new Attendance
            {
                EmployeeId = empId,
                AttendanceDate = DateOnly.FromDateTime(capturedTime),
                LoginTime = capturedTime
            };

            _db.Attendances.Add(attendance);
            await _db.SaveChangesAsync();

            var savedPath = await SavePhotoAsync(Photo, empId, "LOGIN");

            _db.CapturedImages.Add(new CapturedImage
            {
                AttendanceId = attendance.AttendanceId,
                CaptureType = "LOGIN",
                ImagePath = savedPath,
                Latitude = Latitude,
                Longitude = Longitude,
                CapturedAt = capturedTime,
                ClientRecordId = clientGuid
            });

            await _db.SaveChangesAsync();
            return Ok(new { attendanceId = attendance.AttendanceId, loginTime = attendance.LoginTime });
        }
        catch (Exception ex)
        {
            Console.WriteLine("MARK LOGIN ERROR: " + ex.ToString());
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpPost("logout")]
    public async Task<IActionResult> MarkLogout(
        [FromForm] IFormFile Photo,
        [FromForm] decimal Latitude,
        [FromForm] decimal Longitude,
        [FromForm] string CapturedAt,
        [FromForm] string ClientRecordId)
    {
        try
        {
            var empId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var clientGuid = Guid.TryParse(ClientRecordId, out var g) ? g : Guid.NewGuid();
            var capturedTime = DateTime.TryParse(CapturedAt, null, System.Globalization.DateTimeStyles.RoundtripKind, out var dt)
                ? dt.ToUniversalTime()
                : DateTime.UtcNow;

            var existingCapture = await _db.CapturedImages.FirstOrDefaultAsync(c => c.ClientRecordId == clientGuid);
            if (existingCapture != null)
                return Ok(new { attendanceId = existingCapture.AttendanceId, message = "Already recorded." });

            var openSession = await _db.Attendances.FirstOrDefaultAsync(a => a.EmployeeId == empId && a.LogoutTime == null);
            if (openSession == null)
                return BadRequest(new { message = "No active login session found." });

            openSession.LogoutTime = capturedTime;
            var savedPath = await SavePhotoAsync(Photo, empId, "LOGOUT");

            _db.CapturedImages.Add(new CapturedImage
            {
                AttendanceId = openSession.AttendanceId,
                CaptureType = "LOGOUT",
                ImagePath = savedPath,
                Latitude = Latitude,
                Longitude = Longitude,
                CapturedAt = capturedTime,
                ClientRecordId = clientGuid
            });

            await _db.SaveChangesAsync();
            return Ok(new { attendanceId = openSession.AttendanceId, logoutTime = openSession.LogoutTime });
        }
        catch (Exception ex)
        {
            Console.WriteLine("MARK LOGOUT ERROR: " + ex.ToString());
            return StatusCode(500, new { message = ex.Message });
        }
    }

    private async Task<string> SavePhotoAsync(IFormFile file, string empId, string type)
    {
        var folder = Path.Combine(_env.ContentRootPath, "Storage", "Captures", empId);
        Directory.CreateDirectory(folder);

        var fileName = $"{type}_{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid():N}.jpg";
        var fullPath = Path.Combine(folder, fileName);

        using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return Path.Combine("Storage", "Captures", empId, fileName);
    }
}
