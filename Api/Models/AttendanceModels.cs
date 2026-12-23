using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartAttendance.Api.Models;

[Table("Attendance")]
public class Attendance
{
    [Key]
    public int AttendanceId { get; set; }
    public string EmployeeId { get; set; } = string.Empty;
    public DateOnly AttendanceDate { get; set; }
    public DateTime LoginTime { get; set; }
    public DateTime? LogoutTime { get; set; }
}

[Table("CapturedImage")]
public class CapturedImage
{
    [Key]
    public int CaptureId { get; set; }
    public int AttendanceId { get; set; }
    public string CaptureType { get; set; } = string.Empty; // LOGIN or LOGOUT
    public string ImagePath { get; set; } = string.Empty;
    [Column(TypeName = "decimal(9,6)")]
    public decimal Latitude { get; set; }
    [Column(TypeName = "decimal(9,6)")]
    public decimal Longitude { get; set; }
    public DateTime CapturedAt { get; set; }
    public Guid ClientRecordId { get; set; }
}

[Table("LocationLog")]
public class LocationLog
{
    [Key]
    public long LocationId { get; set; }
    public int AttendanceId { get; set; }
    [Column(TypeName = "decimal(9,6)")]
    public decimal? Latitude { get; set; }
    [Column(TypeName = "decimal(9,6)")]
    public decimal? Longitude { get; set; }
    public DateTime RecordedAt { get; set; }
    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;
    public string GpsStatus { get; set; } = "ON"; // ON or OFF
    public Guid ClientRecordId { get; set; }
}
