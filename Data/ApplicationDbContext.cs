using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LirikaClinic.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<DoctorService> DoctorServices => Set<DoctorService>();
    public DbSet<ScheduleDay> ScheduleDays => Set<ScheduleDay>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<DoctorService>()
            .HasKey(ds => new { ds.DoctorId, ds.ServiceId });

        builder.Entity<DoctorService>()
            .HasOne(ds => ds.Doctor)
            .WithMany(d => d.DoctorServices)
            .HasForeignKey(ds => ds.DoctorId);

        builder.Entity<DoctorService>()
            .HasOne(ds => ds.Service)
            .WithMany(s => s.DoctorServices)
            .HasForeignKey(ds => ds.ServiceId);

        builder.Entity<Appointment>()
            .HasOne(a => a.Patient)
            .WithMany(p => p.Appointments)
            .HasForeignKey(a => a.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>()
            .HasOne(a => a.Doctor)
            .WithMany(d => d.Appointments)
            .HasForeignKey(a => a.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>()
            .HasOne(a => a.Service)
            .WithMany()
            .HasForeignKey(a => a.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ScheduleDay>()
            .HasOne(s => s.Doctor)
            .WithMany(d => d.ScheduleDays)
            .HasForeignKey(s => s.DoctorId);

        builder.Entity<Service>().Property(s => s.CurrentPrice).HasPrecision(10, 2);
        builder.Entity<Doctor>().Property(d => d.AppointmentPrice).HasPrecision(10, 2);
        builder.Entity<Appointment>().Property(a => a.Price).HasPrecision(10, 2);

        builder.Entity<ApplicationUser>()
            .HasOne(u => u.Patient)
            .WithMany()
            .HasForeignKey(u => u.PatientId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<ApplicationUser>()
            .HasOne(u => u.Doctor)
            .WithMany()
            .HasForeignKey(u => u.DoctorId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
