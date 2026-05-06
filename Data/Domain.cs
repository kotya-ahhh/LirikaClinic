namespace LirikaClinic.Data;

public static class Roles
{
    public const string Admin = "Administrator";
    public const string Registrar = "Registrar";
    public const string Doctor = "Doctor";
    public const string Patient = "Patient";
}

public enum AppointmentStatus
{
    Scheduled = 0,
    Completed = 1,
    Cancelled = 2,
    NoShow = 3
}

public class Doctor
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string OfficeNumber { get; set; } = string.Empty;
    public decimal AppointmentPrice { get; set; }
    public string? PhotoUrl { get; set; }

    public List<DoctorService> DoctorServices { get; set; } = new();
    public List<ScheduleDay> ScheduleDays { get; set; } = new();
    public List<Appointment> Appointments { get; set; } = new();
}

public class Service
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal CurrentPrice { get; set; }
    public int DurationMinutes { get; set; }

    public List<DoctorService> DoctorServices { get; set; } = new();
}

public class Patient
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public DateOnly BirthDate { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;

    public List<Appointment> Appointments { get; set; } = new();
}

public class Appointment
{
    public int Id { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    public int ServiceId { get; set; }
    public Service Service { get; set; } = null!;

    public decimal Price { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Scheduled;

    public string? Complaints { get; set; }
    public string? Diagnosis { get; set; }
    public string? Treatment { get; set; }
}

public class DoctorService
{
    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    public int ServiceId { get; set; }
    public Service Service { get; set; } = null!;
}

public class ScheduleDay
{
    public int Id { get; set; }
    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    public DayOfWeek DayOfWeek { get; set; }
    public bool IsWorking { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
}
