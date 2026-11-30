using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinic.Models;

namespace VetClinic.Data
{
    // Runs once at startup: applies migrations, then creates the roles, the admin
    // account and some sample data. Every step checks first, so running it again
    // never creates duplicates.
    public static class SeedData
    {
        public const string AdminEmail = "b231200574@sakarya.edu.tr";
        public const string AdminPassword = "sau";

        public static async Task InitializeAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            // Creates the database and tables if they do not exist yet.
            await db.Database.MigrateAsync();

            await SeedRolesAsync(roleManager);
            await CreateUserAsync(userManager, AdminEmail, AdminPassword, "Sistem Yöneticisi", Roles.Admin);

            await SeedClinicAsync(db);
            await SeedServicesAndSpecialtiesAsync(db);
            await SeedVeterinariansAsync(db, userManager);
            await SeedMemberAsync(db, userManager);
        }

        private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
        {
            foreach (var role in Roles.All)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }
        }

        // Creates a login account with a role, or returns the existing one.
        private static async Task<ApplicationUser> CreateUserAsync(
            UserManager<ApplicationUser> userManager, string email, string password, string fullName, string role)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user is null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FullName = fullName
                };

                var result = await userManager.CreateAsync(user, password);
                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Could not create user {email}: {errors}");
                }
            }

            if (!await userManager.IsInRoleAsync(user, role))
            {
                await userManager.AddToRoleAsync(user, role);
            }

            return user;
        }

        private static async Task SeedClinicAsync(ApplicationDbContext db)
        {
            if (await db.Clinics.AnyAsync()) return;

            var clinic = new Clinic
            {
                Name = "Pati Veteriner Kliniği",
                Address = "Serdivan, Sakarya",
                Phone = "0264 000 00 00"
            };

            // Weekdays 09:00-18:00, Saturday 10:00-14:00, Sunday closed.
            foreach (var day in Enum.GetValues<DayOfWeek>())
            {
                clinic.WorkingHours.Add(day switch
                {
                    DayOfWeek.Sunday => new ClinicWorkingHour { DayOfWeek = day, IsClosed = true },
                    DayOfWeek.Saturday => new ClinicWorkingHour { DayOfWeek = day, OpenTime = new(10, 0), CloseTime = new(14, 0) },
                    _ => new ClinicWorkingHour { DayOfWeek = day, OpenTime = new(9, 0), CloseTime = new(18, 0) }
                });
            }

            db.Clinics.Add(clinic);
            await db.SaveChangesAsync();
        }

        private static async Task SeedServicesAndSpecialtiesAsync(ApplicationDbContext db)
        {
            if (!await db.ClinicServices.AnyAsync())
            {
                db.ClinicServices.AddRange(
                    new ClinicService { Name = "Genel Muayene", DurationMinutes = 30, Price = 750, Description = "Genel sağlık kontrolü" },
                    new ClinicService { Name = "Aşı Uygulaması", DurationMinutes = 15, Price = 500, Description = "Karma, kuduz ve diğer aşılar" },
                    new ClinicService { Name = "Kısırlaştırma", DurationMinutes = 120, Price = 4500, Description = "Kısırlaştırma operasyonu" },
                    new ClinicService { Name = "Diş Temizliği", DurationMinutes = 60, Price = 2000, Description = "Diş taşı temizliği" },
                    new ClinicService { Name = "Tıraş ve Bakım", DurationMinutes = 45, Price = 900, Description = "Tüy kesimi, banyo ve tırnak bakımı" });
            }

            if (!await db.Specialties.AnyAsync())
            {
                db.Specialties.AddRange(
                    new Specialty { Name = "Küçük Hayvan" },
                    new Specialty { Name = "Egzotik Hayvan" },
                    new Specialty { Name = "Cerrahi" },
                    new Specialty { Name = "Dermatoloji" });
            }

            await db.SaveChangesAsync();
        }

        private static async Task SeedVeterinariansAsync(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            if (await db.Veterinarians.AnyAsync()) return;

            var services = await db.ClinicServices.ToListAsync();
            var specialties = await db.Specialties.ToListAsync();

            // Vet 1: small animals and surgery; mornings on weekdays.
            var user1 = await CreateUserAsync(userManager, "ayse.yilmaz@vetclinic.com", "vet123",
                "Ayşe Yılmaz", Roles.Veterinarian);
            var vet1 = new Veterinarian
            {
                UserId = user1.Id,
                Title = "Vet. Hek.",
                Bio = "Küçük hayvan hekimliği ve cerrahi alanında 10 yıllık deneyim.",
                Specialties = specialties.Where(s => s.Name is "Küçük Hayvan" or "Cerrahi").ToList(),
                Services = services.Where(s => s.Name is "Genel Muayene" or "Aşı Uygulaması" or "Kısırlaştırma").ToList()
            };
            foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            {
                vet1.Availabilities.Add(new VetAvailability { DayOfWeek = day, StartTime = new(9, 0), EndTime = new(13, 0) });
            }

            // Vet 2: exotic animals and dermatology; afternoons plus Saturday.
            var user2 = await CreateUserAsync(userManager, "mehmet.kaya@vetclinic.com", "vet123",
                "Mehmet Kaya", Roles.Veterinarian);
            var vet2 = new Veterinarian
            {
                UserId = user2.Id,
                Title = "Uzm. Vet. Hek.",
                Bio = "Egzotik hayvanlar ve dermatoloji uzmanı.",
                Specialties = specialties.Where(s => s.Name is "Egzotik Hayvan" or "Dermatoloji").ToList(),
                Services = services.Where(s => s.Name is "Genel Muayene" or "Diş Temizliği" or "Tıraş ve Bakım").ToList()
            };
            foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday })
            {
                vet2.Availabilities.Add(new VetAvailability { DayOfWeek = day, StartTime = new(13, 0), EndTime = new(18, 0) });
            }
            vet2.Availabilities.Add(new VetAvailability { DayOfWeek = DayOfWeek.Saturday, StartTime = new(10, 0), EndTime = new(14, 0) });

            db.Veterinarians.AddRange(vet1, vet2);
            await db.SaveChangesAsync();
        }

        // A sample pet owner with one pet ("Pamuk", the example from the assignment).
        private static async Task SeedMemberAsync(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            var member = await CreateUserAsync(userManager, "uye@vetclinic.com", "uye123", "Örnek Üye", Roles.Member);

            if (await db.Pets.AnyAsync(p => p.OwnerId == member.Id)) return;

            var today = DateOnly.FromDateTime(DateTime.Today);
            var pamuk = new Pet
            {
                OwnerId = member.Id,
                Name = "Pamuk",
                Species = "Kedi",
                Breed = "Van Kedisi",
                BirthDate = today.AddYears(-2),
                WeightKg = 4.2m
            };
            pamuk.Vaccinations.Add(new Vaccination
            {
                VaccineName = "Karma Aşı",
                DateGiven = today.AddMonths(-11),
                NextDoseDate = today.AddMonths(1)
            });
            pamuk.Vaccinations.Add(new Vaccination
            {
                VaccineName = "Kuduz Aşısı",
                DateGiven = today.AddMonths(-6),
                NextDoseDate = today.AddMonths(6)
            });

            db.Pets.Add(pamuk);
            await db.SaveChangesAsync();
        }
    }
}
