using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartAttendance.Api.Models;

[Table("WebUser")]
public class WebUser
{
    [Key]
    public int WebUserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public byte FailedAttempts { get; set; }
    public DateTime? LockoutUntil { get; set; }
    public bool IsActive { get; set; } = true;
}
