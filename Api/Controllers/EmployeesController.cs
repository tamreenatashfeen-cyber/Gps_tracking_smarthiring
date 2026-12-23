using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartAttendance.Api.Data;
using SmartAttendance.Api.DTOs;
using SmartAttendance.Api.Models;

namespace SmartAttendance.Api.Controllers;

[ApiController]
[Route("api/employees")]
[Authorize]
public class EmployeesController : ControllerBase
{
    private readonly AppDbContext _db;

    public EmployeesController(AppDbContext db)
    {
        _db = db;
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> CreateEmployee([FromBody] CreateEmployeeRequest req)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var empId = req.EmployeeId.Trim();
        var cnic = req.CNIC.Trim();

        if (await _db.Employees.AnyAsync(e => e.EmployeeId == empId))
            return Conflict(new { message = "Employee ID already exists." });

        if (await _db.Employees.AnyAsync(e => e.CNIC == cnic))
            return Conflict(new { message = "CNIC already exists." });

        var webUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var emp = new Employee
        {
            EmployeeId = empId,
            Name = req.Name.Trim(),
            FatherName = req.FatherName.Trim(),
            CNIC = cnic,
            Phone = req.Phone.Trim(),
            Address = req.Address.Trim(),
            JobTitle = req.JobTitle.Trim(),
            MonthlySalary = req.MonthlySalary,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            IsActive = true,
            CreatedBy = webUserId,
            CreatedAt = DateTime.UtcNow
        };

        _db.Employees.Add(emp);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAll), new { id = emp.EmployeeId }, new
        {
            emp.EmployeeId,
            emp.Name,
            emp.JobTitle,
            emp.MonthlySalary
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var list = await _db.Employees
            .OrderByDescending(e => e.CreatedAt)
            .Select(e => new
            {
                e.EmployeeId,
                e.Name,
                e.FatherName,
                e.CNIC,
                e.Phone,
                e.JobTitle,
                e.MonthlySalary,
                e.IsActive
            })
            .ToListAsync();

        return Ok(list);
    }
}
