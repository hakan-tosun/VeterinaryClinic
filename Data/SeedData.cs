using Microsoft.AspNetCore.Identity;
using VeterinaryClinic.Models;
using Microsoft.EntityFrameworkCore;

namespace VeterinaryClinic.Data
{
    public static class SeedData
    {
        public static async Task InitializeAsync(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

            // Başlangıç klinik kaydının oluşturulması
            if (!await context.Clinics.AnyAsync())
            {
                var clinic = new Clinic
                {
                    Name = "Veteriner Kliniği",
                    Address = "Sakarya",
                    PhoneNumber = "02640000000",
                    Email = "klinik@example.com"
                };

                context.Clinics.Add(clinic);
                await context.SaveChangesAsync();
            }

            // Kliniğin başlangıç çalışma saatlerinin oluşturulması
            var existingClinic = await context.Clinics.FirstAsync();

            var existingDays = await context.ClinicWorkingHours
                .Where(h => h.ClinicId == existingClinic.Id)
                .Select(h => h.DayOfWeek)
                .ToListAsync();

            foreach (DayOfWeek day in Enum.GetValues<DayOfWeek>())
            {
                if (!existingDays.Contains(day))
                {
                    var workingHour = new ClinicWorkingHour
                    {
                        ClinicId = existingClinic.Id,
                        DayOfWeek = day,
                        OpeningTime = new TimeOnly(9, 0),
                        ClosingTime = new TimeOnly(18, 0),
                        IsClosed = day == DayOfWeek.Sunday
                    };

                    context.ClinicWorkingHours.Add(workingHour);
                }
            }

            await context.SaveChangesAsync();

            var roleManager = serviceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            var userManager = serviceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var configuration = serviceProvider
                .GetRequiredService<IConfiguration>();

            // Rollerin oluşturulması
            string[] roles = { "Admin", "Veterinarian", "Member" };

            foreach (string role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var result = await roleManager.CreateAsync(
                        new IdentityRole(role));

                    if (!result.Succeeded)
                    {
                        throw new InvalidOperationException(
                            $"Rol oluşturulamadı: {role}");
                    }
                }
            }

            // Admin bilgilerinin okunması
            string? adminEmail = configuration["AdminSettings:Email"];
            string? adminPassword = configuration["AdminSettings:Password"];

            if (string.IsNullOrWhiteSpace(adminEmail) ||
                string.IsNullOrWhiteSpace(adminPassword))
            {
                return;
            }

            // Admin hesabının kontrol edilmesi
            var admin = await userManager.FindByEmailAsync(adminEmail);

            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FirstName = "Sistem",
                    LastName = "Yöneticisi",
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(admin, adminPassword);

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        string.Join(", ", result.Errors.Select(e => e.Description)));
                }

                // Admin rolünün atanması
                var roleResult = await userManager.AddToRoleAsync(admin, "Admin");

                if (!roleResult.Succeeded)
                {
                    await userManager.DeleteAsync(admin);

                    throw new InvalidOperationException(
                        string.Join(", ", roleResult.Errors.Select(e => e.Description)));
                }
            }
            else if (!await userManager.IsInRoleAsync(admin, "Admin"))
            {
                throw new InvalidOperationException(
                    "Belirtilen e-posta başka bir kullanıcı hesabına ait.");
            }
        }
    }
}