namespace SmartAttendance.Web.Models;

public class LocationLogItem
{
    public long LocationId { get; set; }
    public int AttendanceId { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public DateTime RecordedAt { get; set; }
    public string GpsStatus { get; set; } = string.Empty;
}

public class EmployeeLocationViewModel
{
    public string EmployeeId { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
    public List<LocationLogItem> Logs { get; set; } = new();
}

public class CaptureImageItem
{
    public int CaptureId { get; set; }
    public int AttendanceId { get; set; }
    public string CaptureType { get; set; } = string.Empty;
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public DateTime CapturedAt { get; set; }
}

public class AttendanceImagesViewModel
{
    public string EmployeeId { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
    public List<CaptureImageItem> Captures { get; set; } = new();
}

public class DailyAttendanceItem
{
    public string Date { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? LoginTime { get; set; }
    public DateTime? LogoutTime { get; set; }
}

public class MonthlyAttendanceViewModel
{
    public string EmployeeId { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Month { get; set; }
    public int TotalDays { get; set; }
    public int PresentDays { get; set; }
    public int AbsentDays { get; set; }
    public List<DailyAttendanceItem> Days { get; set; } = new();
}

public class SalaryReportViewModel
{
    public string EmployeeId { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal MonthlySalary { get; set; }
    public int TotalDaysInMonth { get; set; }
    public int PresentDays { get; set; }
    public decimal CalculatedSalary { get; set; }
}
