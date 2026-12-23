using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SmartAttendance.Web.Filters;
using SmartAttendance.Web.Models;
using SmartAttendance.Web.Services;

namespace SmartAttendance.Web.Controllers;

[RoleAuthorize("ADMIN")]
public class EmployeesController : Controller
{
    private readonly ApiClient _api;

    public EmployeesController(ApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var (success, body, _) = await _api.GetAsync("/api/employees");
        var list = success
            ? JsonSerializer.Deserialize<List<EmployeeListItem>>(body, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new()
            : new();

        return View(list);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateEmployeeViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var (success, body, _) = await _api.PostAsync("/api/employees", model);
        if (!success)
        {
            using var doc = JsonDocument.Parse(body);
            var msg = doc.RootElement.TryGetProperty("message", out var m) ? m.GetString() : "Could not add employee.";
            ViewBag.Error = msg;
            return View(model);
        }

        TempData["Success"] = $"Employee {model.EmployeeId} ({model.Name}) added successfully!";
        return RedirectToAction("Index");
    }
}
