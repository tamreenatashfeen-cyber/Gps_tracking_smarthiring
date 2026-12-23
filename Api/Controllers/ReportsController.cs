using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartAttendance.Api.Data;

namespace SmartAttendance.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = "ADMIN,HR")]
public class ReportsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public ReportsController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    [HttpGet("images")]
    public async Task<IActionResult> GetAttendanceImages([FromQuery] string employeeId, [FromQuery] DateOnly date)
    {
        if (string.IsNullOrWhiteSpace(employeeId))
            return BadRequest(new { message = "Employee ID is required." });

        var emp = await _db.Employees.FirstOrDefaultAsync(e => e.EmployeeId == employeeId.Trim());
        if (emp == null)
            return NotFound(new { message = "Employee not found." });

        var attendances = await _db.Attendances
            .Where(a => a.EmployeeId == emp.EmployeeId && a.AttendanceDate == date)
            .ToListAsync();

        var attIds = attendances.Select(a => a.AttendanceId).ToList();

        var captures = await _db.CapturedImages
            .Where(c => attIds.Contains(c.AttendanceId))
            .OrderBy(c => c.CapturedAt)
            .Select(c => new
            {
                c.CaptureId,
                c.AttendanceId,
                c.CaptureType,
                c.Latitude,
                c.Longitude,
                c.CapturedAt
            })
            .ToListAsync();

        return Ok(new
        {
            employeeId = emp.EmployeeId,
            employeeName = emp.Name,
            date = date.ToString("yyyy-MM-dd"),
            captures
        });
    }

    [HttpGet("image-file/{captureId:int}")]
    public async Task<IActionResult> GetImageFile(int captureId)
    {
        var capture = await _db.CapturedImages.FirstOrDefaultAsync(c => c.CaptureId == captureId);
        if (capture == null)
            return NotFound();

        var fullPath = Path.Combine(_env.ContentRootPath, capture.ImagePath);
        if (!System.IO.File.Exists(fullPath))
            return NotFound(new { message = "Image file missing on disk." });

        var bytes = await System.IO.File.ReadAllBytesAsync(fullPath);
        return File(bytes, "image/jpeg");
    }

    [HttpGet("attendance")]
    public async Task<IActionResult> GetAttendance([FromQuery] string employeeId, [FromQuery] int year, [FromQuery] int month)
    {
        if (string.IsNullOrWhiteSpace(employeeId))
            return BadRequest(new { message = "Employee ID is required." });

        var emp = await _db.Employees.FirstOrDefaultAsync(e => e.EmployeeId == employeeId.Trim());
        if (emp == null)
            return NotFound(new { message = "Employee not found." });

        int daysInMonth = DateTime.DaysInMonth(year, month);
        var startDate = new DateOnly(year, month, 1);
        var endDate = new DateOnly(year, month, daysInMonth);

        var records = await _db.Attendances
            .Where(a => a.EmployeeId == emp.EmployeeId && a.AttendanceDate >= startDate && a.AttendanceDate <= endDate)
            .ToListAsync();

        var dailyList = new List<object>();
        for (int day = 1; day <= daysInMonth; day++)
        {
            var current = new DateOnly(year, month, day);
            var rec = records.FirstOrDefault(r => r.AttendanceDate == current);

            dailyList.Add(new
            {
                date = current.ToString("yyyy-MM-dd"),
                status = rec != null ? "Present" : "Absent",
                loginTime = rec?.LoginTime,
                logoutTime = rec?.LogoutTime
            });
        }

        int presentCount = records.Select(r => r.AttendanceDate).Distinct().Count();

        return Ok(new
        {
            employeeId = emp.EmployeeId,
            employeeName = emp.Name,
            year,
            month,
            totalDays = daysInMonth,
            presentDays = presentCount,
            absentDays = daysInMonth - presentCount,
            days = dailyList
        });
    }

    [HttpGet("salary")]
    public async Task<IActionResult> GetSalary([FromQuery] string employeeId, [FromQuery] int year, [FromQuery] int month)
    {
        if (string.IsNullOrWhiteSpace(employeeId))
            return BadRequest(new { message = "Employee ID is required." });

        var emp = await _db.Employees.FirstOrDefaultAsync(e => e.EmployeeId == employeeId.Trim());
        if (emp == null)
            return NotFound(new { message = "Employee not found." });

        int totalDaysInMonth = DateTime.DaysInMonth(year, month);
        var startDate = new DateOnly(year, month, 1);
        var endDate = new DateOnly(year, month, totalDaysInMonth);

        int distinctPresentDays = await _db.Attendances
            .Where(a => a.EmployeeId == emp.EmployeeId && a.AttendanceDate >= startDate && a.AttendanceDate <= endDate)
            .Select(a => a.AttendanceDate)
            .Distinct()
            .CountAsync();

        decimal perDaySalary = emp.MonthlySalary / totalDaysInMonth;
        decimal calculatedSalary = Math.Round(perDaySalary * distinctPresentDays, 2);

        return Ok(new
        {
            employeeId = emp.EmployeeId,
            employeeName = emp.Name,
            jobTitle = emp.JobTitle,
            year,
            month,
            monthlySalary = emp.MonthlySalary,
            totalDaysInMonth,
            presentDays = distinctPresentDays,
            calculatedSalary
        });
    }
}
