using Microsoft.EntityFrameworkCore;
using SmartAttendance.Api.Models;

namespace SmartAttendance.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<WebUser> WebUsers => Set<WebUser>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<CapturedImage> CapturedImages => Set<CapturedImage>();
    public DbSet<LocationLog> LocationLogs => Set<LocationLog>();
}
