using LirikaClinic.Data;
using Microsoft.EntityFrameworkCore;

namespace LirikaClinic.Services;

public class BookingService
{
    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;

    public const int SlotGranularityMinutes = 15;
    public const int CancelDeadlineHours = 24;

    public BookingService(IDbContextFactory<ApplicationDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task<List<DateTime>> GetFreeSlotsAsync(int doctorId, int serviceId, DateOnly date)
    {
        var result = new List<DateTime>();

        await using var db = await _dbFactory.CreateDbContextAsync();

        var service = await db.Services.FindAsync(serviceId);
        if (service is null) return result;

        var schedule = await db.ScheduleDays
            .FirstOrDefaultAsync(s => s.DoctorId == doctorId && s.DayOfWeek == date.DayOfWeek && s.IsWorking);
        if (schedule is null) return result;

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = date.ToDateTime(TimeOnly.MaxValue);

        var busy = await db.Appointments
            .Where(a => a.DoctorId == doctorId
                        && a.Status == AppointmentStatus.Scheduled
                        && a.StartTime >= dayStart && a.StartTime <= dayEnd)
            .Select(a => new { a.StartTime, a.EndTime })
            .ToListAsync();

        var now = DateTime.Now;
        var duration = service.DurationMinutes;
        var workEnd = date.ToDateTime(schedule.EndTime);
        var cursor = date.ToDateTime(schedule.StartTime);

        while (cursor.AddMinutes(duration) <= workEnd)
        {
            var slotStart = cursor;
            var slotEnd = cursor.AddMinutes(duration);

            var overlaps = busy.Any(b => b.StartTime < slotEnd && slotStart < b.EndTime);
            if (!overlaps && slotStart >= now)
                result.Add(slotStart);

            cursor = cursor.AddMinutes(SlotGranularityMinutes);
        }

        return result;
    }

    public async Task<(bool ok, string? error)> BookAsync(int doctorId, int serviceId, int patientId, DateTime start)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();

        var service = await db.Services.FindAsync(serviceId);
        if (service is null) return (false, "Услуга не найдена.");

        var doctor = await db.Doctors.FindAsync(doctorId);
        if (doctor is null) return (false, "Врач не найден.");

        var patientExists = await db.Patients.AnyAsync(p => p.Id == patientId);
        if (!patientExists) return (false, "Пациент не найден.");

        var offersService = await db.DoctorServices.AnyAsync(ds => ds.DoctorId == doctorId && ds.ServiceId == serviceId);
        if (!offersService) return (false, "Врач не оказывает выбранную услугу.");

        var end = start.AddMinutes(service.DurationMinutes);

        if (start < DateTime.Now)
            return (false, "Нельзя записаться на прошедшее время.");

        var date = DateOnly.FromDateTime(start);
        var schedule = await db.ScheduleDays
            .FirstOrDefaultAsync(s => s.DoctorId == doctorId && s.DayOfWeek == date.DayOfWeek && s.IsWorking);
        if (schedule is null)
            return (false, "В этот день врач не принимает.");

        var workStart = date.ToDateTime(schedule.StartTime);
        var workEnd = date.ToDateTime(schedule.EndTime);
        if (start < workStart || end > workEnd)
            return (false, "Выбранное время вне графика работы врача.");

        var doctorBusy = await db.Appointments.AnyAsync(a =>
            a.DoctorId == doctorId &&
            a.Status == AppointmentStatus.Scheduled &&
            a.StartTime < end && start < a.EndTime);
        if (doctorBusy)
            return (false, "Врач уже занят в это время.");

        var patientBusy = await db.Appointments.AnyAsync(a =>
            a.PatientId == patientId &&
            a.Status == AppointmentStatus.Scheduled &&
            a.StartTime < end && start < a.EndTime);
        if (patientBusy)
            return (false, "У пациента уже есть запись на это время.");

        var appointment = new Appointment
        {
            DoctorId = doctorId,
            ServiceId = serviceId,
            PatientId = patientId,
            StartTime = start,
            EndTime = end,
            Price = service.CurrentPrice,
            Status = AppointmentStatus.Scheduled
        };

        db.Appointments.Add(appointment);
        await db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool ok, string? error)> CancelAsync(int appointmentId, int? requirePatientId = null, bool enforceDeadline = true)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();

        var appointment = await db.Appointments.FindAsync(appointmentId);
        if (appointment is null) return (false, "Запись не найдена.");

        if (requirePatientId is int pid && appointment.PatientId != pid)
            return (false, "Нет доступа к этой записи.");

        if (appointment.Status != AppointmentStatus.Scheduled)
            return (false, "Эту запись нельзя отменить.");

        if (enforceDeadline && appointment.StartTime - DateTime.Now < TimeSpan.FromHours(CancelDeadlineHours))
            return (false, $"Отмена возможна не позднее чем за {CancelDeadlineHours} ч до начала приёма.");

        appointment.Status = AppointmentStatus.Cancelled;
        await db.SaveChangesAsync();
        return (true, null);
    }
}
