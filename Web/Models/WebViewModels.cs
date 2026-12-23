using System.ComponentModel.DataAnnotations;

namespace SmartAttendance.Web.Models;

public class LoginViewModel
{
    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
}

public class LoginApiResponse
{
    public string Token { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public int WebUserId { get; set; }
}

public class CreateEmployeeViewModel
{
    [Required(ErrorMessage = "Employee ID is required")]
    public string EmployeeId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Name is required")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Father Name is required")]
    public string FatherName { get; set; } = string.Empty;

    [Required(ErrorMessage = "CNIC is required")]
    [RegularExpression(@"^\d{5}-\d{7}-\d{1}$", ErrorMessage = "Format must be 35202-1234567-1")]
    public string CNIC { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone is required")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Address is required")]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Job Title is required")]
    public string JobTitle { get; set; } = string.Empty;

    [Required]
    [Range(0, 10000000, ErrorMessage = "Salary must be 0 or greater")]
    public decimal MonthlySalary { get; set; }

    [Required]
    [MinLength(6, ErrorMessage = "Password must be at least 6 characters")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
}

public class EmployeeListItem
{
    public string EmployeeId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string FatherName { get; set; } = string.Empty;
    public string CNIC { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public decimal MonthlySalary { get; set; }
    public bool IsActive { get; set; }
}
