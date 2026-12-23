// FILE: Web/Controllers/AccountController.cs — REPLACE ENTIRE FILE
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SmartAttendance.Web.Models;
using SmartAttendance.Web.Services;

namespace SmartAttendance.Web.Controllers;

public class AccountController : Controller
{
    private readonly ApiClient _api;

    public AccountController(ApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    public IActionResult Login()
    {
        if (!string.IsNullOrEmpty(HttpContext.Session.GetString("JwtToken")))
            return RedirectToAction("Index", "Home");

        ViewBag.SelectedRole = "ADMIN";
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model, string SelectedRole = "ADMIN")
    {
        ViewBag.SelectedRole = SelectedRole;
        if (!ModelState.IsValid)
            return View(model);

        var (success, body, _) = await _api.PostAsync("/api/auth/web-login", model);
        if (!success)
        {
            using var doc = JsonDocument.Parse(body);
            var msg = doc.RootElement.TryGetProperty("message", out var m) ? m.GetString() : "Login failed.";
            ViewBag.Error = msg;
            return View(model);
        }

        var data = JsonSerializer.Deserialize<LoginApiResponse>(body, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

        if (!string.Equals(data.Role, SelectedRole, StringComparison.OrdinalIgnoreCase))
        {
            ViewBag.Error = $"This account belongs to {data.Role}. Please switch to the {data.Role} Portal tab above.";
            return View(model);
        }

        HttpContext.Session.SetString("JwtToken", data.Token);
        HttpContext.Session.SetString("UserRole", data.Role);
        HttpContext.Session.SetString("FullName", data.FullName);

        return RedirectToAction("Index", "Home");
    }

    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Login");
    }
}
