using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SmartAttendance.Web.Filters;
using SmartAttendance.Web.Models;
using SmartAttendance.Web.Services;

namespace SmartAttendance.Web.Controllers;

[RoleAuthorize("ADMIN", "HR")]
public class ReportsController : Controller
{
    private readonly ApiClient _api;
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public ReportsController(ApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    [RoleAuthorize("ADMIN")]
    public async Task<IActionResult> Location(string? employeeId, string? date)
    {
        ViewBag.EmployeeId = employeeId ?? "";
        ViewBag.Date = date ?? DateTime.Today.ToString("yyyy-MM-dd");

        if (string.IsNullOrWhiteSpace(employeeId) || string.IsNullOrWhiteSpace(date))
            return View(null);

        var (success, body, _) = await _api.GetAsync($"/api/location?employeeId={Uri.EscapeDataString(employeeId.Trim())}&date={date}");
        if (!success)
        {
            ViewBag.Error = ExtractError(body, "Could not fetch location logs.");
            return View(null);
        }

        var model = JsonSerializer.Deserialize<EmployeeLocationViewModel>(body, JsonOpts);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Images(string? employeeId, string? date)
    {
        ViewBag.EmployeeId = employeeId ?? "";
        ViewBag.Date = date ?? DateTime.Today.ToString("yyyy-MM-dd");

        if (string.IsNullOrWhiteSpace(employeeId) || string.IsNullOrWhiteSpace(date))
            return View(null);

        var (success, body, _) = await _api.GetAsync($"/api/reports/images?employeeId={Uri.EscapeDataString(employeeId.Trim())}&date={date}");
        if (!success)
        {
            ViewBag.Error = ExtractError(body, "Could not fetch attendance images.");
            return View(null);
        }

        var model = JsonSerializer.Deserialize<AttendanceImagesViewModel>(body, JsonOpts);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> ImageProxy(int captureId)
    {
        var (success, bytes) = await _api.GetBytesAsync($"/api/reports/image-file/{captureId}");
        if (!success) return NotFound();
        return File(bytes, "image/jpeg");
    }

    [HttpGet]
    public async Task<IActionResult> Attendance(string? employeeId, int? year, int? month)
    {
        int y = year ?? DateTime.Today.Year;
        int m = month ?? DateTime.Today.Month;
        ViewBag.EmployeeId = employeeId ?? "";
        ViewBag.Year = y;
        ViewBag.Month = m;

        if (string.IsNullOrWhiteSpace(employeeId))
            return View(null);

        var (success, body, _) = await _api.GetAsync($"/api/reports/attendance?employeeId={Uri.EscapeDataString(employeeId.Trim())}&year={y}&month={m}");
        if (!success)
        {
            ViewBag.Error = ExtractError(body, "Could not fetch attendance report.");
            return View(null);
        }

        var model = JsonSerializer.Deserialize<MonthlyAttendanceViewModel>(body, JsonOpts);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Salary(string? employeeId, int? year, int? month)
    {
        int y = year ?? DateTime.Today.Year;
        int m = month ?? DateTime.Today.Month;
        ViewBag.EmployeeId = employeeId ?? "";
        ViewBag.Year = y;
        ViewBag.Month = m;

        if (string.IsNullOrWhiteSpace(employeeId))
            return View(null);

        var (success, body, _) = await _api.GetAsync($"/api/reports/salary?employeeId={Uri.EscapeDataString(employeeId.Trim())}&year={y}&month={m}");
        if (!success)
        {
            ViewBag.Error = ExtractError(body, "Could not calculate salary.");
            return View(null);
        }

        var model = JsonSerializer.Deserialize<SalaryReportViewModel>(body, JsonOpts);
        return View(model);
    }

    private static string ExtractError(string body, string fallback)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("message", out var m))
                return m.GetString() ?? fallback;
        }
        catch { }
        return fallback;
    }
}
