using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LirikaClinic.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider sp)
    {
        var dbFactory = sp.GetRequiredService<IDbContextFactory<ApplicationDbContext>>();
        await using var db = await dbFactory.CreateDbContextAsync();
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in new[] { Roles.Admin, Roles.Registrar, Roles.Doctor, Roles.Patient })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        await EnsureStaffUser(userManager, "admin@lirika.by", "Admin#2026", "Администратор Клиники", Roles.Admin);
        await EnsureStaffUser(userManager, "registrar@lirika.by", "Reg#2026", "Регистратор Иванова И. И.", Roles.Registrar);

        if (!db.Services.Any())
        {
            db.Services.AddRange(
                new Service { Name = "Консультация терапевта", Description = "Первичный приём врача-терапевта", CurrentPrice = 35m, DurationMinutes = 30 },
                new Service { Name = "Консультация кардиолога", Description = "Приём врача-кардиолога с расшифровкой ЭКГ", CurrentPrice = 60m, DurationMinutes = 40 },
                new Service { Name = "УЗИ брюшной полости", Description = "Ультразвуковое исследование органов брюшной полости", CurrentPrice = 50m, DurationMinutes = 20 },
                new Service { Name = "Общий анализ крови", Description = "Забор и лабораторный анализ крови", CurrentPrice = 25m, DurationMinutes = 15 },
                new Service { Name = "Консультация невролога", Description = "Приём врача-невролога", CurrentPrice = 45m, DurationMinutes = 30 });
            await db.SaveChangesAsync();
        }

        if (!db.Doctors.Any())
        {
            var therapy = db.Services.First(s => s.Name == "Консультация терапевта");
            var cardio = db.Services.First(s => s.Name == "Консультация кардиолога");
            var uzi = db.Services.First(s => s.Name == "УЗИ брюшной полости");
            var blood = db.Services.First(s => s.Name == "Общий анализ крови");
            var neuro = db.Services.First(s => s.Name == "Консультация невролога");

            var d1 = new Doctor { FullName = "Петров Сергей Андреевич", Specialization = "Терапевт", Category = "Высшая", OfficeNumber = "101", AppointmentPrice = 35m, PhotoUrl = "/img/doctor-1.svg" };
            var d2 = new Doctor { FullName = "Сидорова Мария Викторовна", Specialization = "Кардиолог", Category = "Первая", OfficeNumber = "204", AppointmentPrice = 60m, PhotoUrl = "/img/doctor-2.svg" };
            var d3 = new Doctor { FullName = "Козлов Дмитрий Игоревич", Specialization = "Невролог", Category = "Высшая", OfficeNumber = "305", AppointmentPrice = 45m, PhotoUrl = "/img/doctor-3.svg" };
            db.Doctors.AddRange(d1, d2, d3);
            await db.SaveChangesAsync();

            db.DoctorServices.AddRange(
                new DoctorService { DoctorId = d1.Id, ServiceId = therapy.Id },
                new DoctorService { DoctorId = d1.Id, ServiceId = blood.Id },
                new DoctorService { DoctorId = d2.Id, ServiceId = cardio.Id },
                new DoctorService { DoctorId = d2.Id, ServiceId = uzi.Id },
                new DoctorService { DoctorId = d3.Id, ServiceId = neuro.Id });

            foreach (var doc in new[] { d1, d2, d3 })
            {
                for (var day = DayOfWeek.Monday; day <= DayOfWeek.Friday; day++)
                {
                    db.ScheduleDays.Add(new ScheduleDay
                    {
                        DoctorId = doc.Id,
                        DayOfWeek = day,
                        IsWorking = true,
                        StartTime = new TimeOnly(9, 0),
                        EndTime = new TimeOnly(17, 0)
                    });
                }
            }
            await db.SaveChangesAsync();

            await EnsureLinkedUser(userManager, "petrov@lirika.by", "Doc#2026", d1.FullName, Roles.Doctor, doctorId: d1.Id);
            await EnsureLinkedUser(userManager, "sidorova@lirika.by", "Doc#2026", d2.FullName, Roles.Doctor, doctorId: d2.Id);
            await EnsureLinkedUser(userManager, "kozlov@lirika.by", "Doc#2026", d3.FullName, Roles.Doctor, doctorId: d3.Id);
        }

        if (!db.Patients.Any())
        {
            var patient = new Patient
            {
                FullName = "Романовская Елена Александровна",
                BirthDate = new DateOnly(2003, 5, 14),
                Gender = "Женский",
                Phone = "+375 (29) 123-45-67",
                Address = "г. Минск, ул. Независимости, 1"
            };
            db.Patients.Add(patient);
            await db.SaveChangesAsync();

            await EnsureLinkedUser(userManager, "patient@lirika.by", "Pat#2026", patient.FullName, Roles.Patient, patientId: patient.Id);
        }

        var seedPhotos = new Dictionary<string, string>
        {
            ["Петров Сергей Андреевич"] = "/img/doctor-1.svg",
            ["Сидорова Мария Викторовна"] = "/img/doctor-2.svg",
            ["Козлов Дмитрий Игоревич"] = "/img/doctor-3.svg"
        };
        var missingPhoto = await db.Doctors.Where(d => d.PhotoUrl == null).ToListAsync();
        var changed = false;
        foreach (var doc in missingPhoto)
        {
            if (seedPhotos.TryGetValue(doc.FullName, out var url))
            {
                doc.PhotoUrl = url;
                changed = true;
            }
        }
        if (changed) await db.SaveChangesAsync();
    }

    private static async Task EnsureStaffUser(UserManager<ApplicationUser> um, string email, string password, string fullName, string role)
    {
        if (await um.FindByEmailAsync(email) is not null) return;

        var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = fullName };
        var result = await um.CreateAsync(user, password);
        if (result.Succeeded)
            await um.AddToRoleAsync(user, role);
    }

    private static async Task EnsureLinkedUser(UserManager<ApplicationUser> um, string email, string password, string fullName, string role, int? doctorId = null, int? patientId = null)
    {
        if (await um.FindByEmailAsync(email) is not null) return;

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            DoctorId = doctorId,
            PatientId = patientId
        };
        var result = await um.CreateAsync(user, password);
        if (result.Succeeded)
            await um.AddToRoleAsync(user, role);
    }
}
