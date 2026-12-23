using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartAttendance.Api.Models;

[Table("Employee")]
public class Employee
{
    [Key]
    public string EmployeeId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string FatherName { get; set; } = string.Empty;
    public string CNIC { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    [Column(TypeName = "decimal(10,2)")]
    public decimal MonthlySalary { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public byte FailedAttempts { get; set; }
    public DateTime? LockoutUntil { get; set; }
    public bool IsActive { get; set; } = true;
    public int CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
