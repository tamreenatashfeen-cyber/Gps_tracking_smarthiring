using System.ComponentModel.DataAnnotations;

namespace SmartAttendance.Api.DTOs;

public class CreateEmployeeRequest
{
    [Required]
    public string EmployeeId { get; set; } = string.Empty;

    [Required]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string FatherName { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^\d{5}-\d{7}-\d{1}$", ErrorMessage = "CNIC must match format 35202-1234567-1.")]
    public string CNIC { get; set; } = string.Empty;

    [Required]
    public string Phone { get; set; } = string.Empty;

    [Required]
    public string Address { get; set; } = string.Empty;

    [Required]
    public string JobTitle { get; set; } = string.Empty;

    [Range(0, 10000000, ErrorMessage = "Monthly salary must be 0 or greater.")]
    public decimal MonthlySalary { get; set; }

    [Required]
    [MinLength(6, ErrorMessage = "Password must be at least 6 characters.")]
    public string Password { get; set; } = string.Empty;
}
