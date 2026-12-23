using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartAttendance.Api.Data;
using SmartAttendance.Api.DTOs;
using SmartAttendance.Api.Models;

namespace SmartAttendance.Api.Controllers;

[ApiController]
[Route("api/location")]
[Authorize]
public class LocationController : ControllerBase
{
    private readonly AppDbContext _db;

    public LocationController(AppDbContext db)
    {
        _db = db;
    }

    [HttpPost]
    [Authorize(Roles = "EMPLOYEE")]
    public async Task<IActionResult> PostLocations([FromBody] List<LocationItemDto> items)
    {
        if (items == null || items.Count == 0)
            return BadRequest(new { message = "No location records provided." });

        int inserted = 0;
        var syncedIds = new List<Guid>();

        foreach (var item in items)
        {
            bool exists = await _db.LocationLogs.AnyAsync(l => l.ClientRecordId == item.ClientRecordId);
            if (exists)
            {
                syncedIds.Add(item.ClientRecordId);
                continue;
            }

            var gps = item.GpsStatus?.ToUpper() == "OFF" ? "OFF" : "ON";

            _db.LocationLogs.Add(new LocationLog
            {
                AttendanceId = item.AttendanceId,
                Latitude = gps == "ON" ? item.Latitude : null,
                Longitude = gps == "ON" ? item.Longitude : null,
                RecordedAt = item.RecordedAt,
                ReceivedAt = DateTime.UtcNow,
                GpsStatus = gps,
                ClientRecordId = item.ClientRecordId
            });

            syncedIds.Add(item.ClientRecordId);
            inserted++;
        }

        await _db.SaveChangesAsync();
        return Ok(new { inserted, syncedClientRecordIds = syncedIds });
    }

    [HttpGet]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> GetLocations([FromQuery] string employeeId, [FromQuery] DateOnly date)
    {
        if (string.IsNullOrWhiteSpace(employeeId))
            return BadRequest(new { message = "Employee ID is required." });

        var emp = await _db.Employees.FirstOrDefaultAsync(e => e.EmployeeId == employeeId.Trim());
        if (emp == null)
            return NotFound(new { message = "Employee not found." });

        var attendanceIds = await _db.Attendances
            .Where(a => a.EmployeeId == emp.EmployeeId && a.AttendanceDate == date)
            .Select(a => a.AttendanceId)
            .ToListAsync();

        var logs = await _db.LocationLogs
            .Where(l => attendanceIds.Contains(l.AttendanceId))
            .OrderBy(l => l.RecordedAt)
            .Select(l => new
            {
                l.LocationId,
                l.AttendanceId,
                l.Latitude,
                l.Longitude,
                l.RecordedAt,
                l.GpsStatus
            })
            .ToListAsync();

        return Ok(new
        {
            employeeId = emp.EmployeeId,
            employeeName = emp.Name,
            date = date.ToString("yyyy-MM-dd"),
            logs
        });
    }
}
