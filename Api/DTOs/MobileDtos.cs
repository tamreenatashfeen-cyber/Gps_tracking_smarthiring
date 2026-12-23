using System.ComponentModel.DataAnnotations;

namespace SmartAttendance.Api.DTOs;

public class EmployeeLoginRequest
{
    [Required]
    public string EmployeeId { get; set; } = string.Empty;
    [Required]
    public string Password { get; set; } = string.Empty;
}

public class EmployeeLoginResponse
{
    public string Token { get; set; } = string.Empty;
    public string EmployeeId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int? OpenAttendanceId { get; set; }
    public DateTime? OpenLoginTime { get; set; }
}

public class AttendanceCaptureForm
{
    [Required]
    public IFormFile Photo { get; set; } = null!;
    [Required]
    public decimal Latitude { get; set; }
    [Required]
    public decimal Longitude { get; set; }
    [Required]
    public DateTime CapturedAt { get; set; }
    [Required]
    public Guid ClientRecordId { get; set; }
}

public class LocationItemDto
{
    [Required]
    public int AttendanceId { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    [Required]
    public DateTime RecordedAt { get; set; }
    [Required]
    public string GpsStatus { get; set; } = "ON";
    [Required]
    public Guid ClientRecordId { get; set; }
}
