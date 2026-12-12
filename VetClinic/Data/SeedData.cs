using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinic.Models;
using VetClinic.Services;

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
            var photos = scope.ServiceProvider.GetRequiredService<IPhotoStorage>();
            var env = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();

            // Creates the database and tables if they do not exist yet.
            await db.Database.MigrateAsync();

            await SeedRolesAsync(roleManager);
            await CreateUserAsync(userManager, AdminEmail, AdminPassword, "System Administrator", Roles.Admin);

            await SeedClinicAsync(db);
            await SeedServicesAndSpecialtiesAsync(db);
            await SeedVeterinariansAsync(db, userManager);
            await SeedMemberAsync(db, userManager, photos, env);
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
                Name = "Pati Veterinary Clinic",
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
                    new ClinicService { Name = "General Examination", DurationMinutes = 30, Price = 750, Description = "General health check" },
                    new ClinicService { Name = "Vaccination", DurationMinutes = 15, Price = 500, Description = "Combination, rabies and other vaccines" },
                    new ClinicService { Name = "Spaying and Neutering", DurationMinutes = 120, Price = 4500, Description = "Spaying or neutering operation" },
                    new ClinicService { Name = "Dental Cleaning", DurationMinutes = 60, Price = 2000, Description = "Tartar removal" },
                    new ClinicService { Name = "Grooming", DurationMinutes = 45, Price = 900, Description = "Haircut, bath and nail care" });
            }

            if (!await db.Specialties.AnyAsync())
            {
                db.Specialties.AddRange(
                    new Specialty { Name = "Small Animals" },
                    new Specialty { Name = "Exotic Animals" },
                    new Specialty { Name = "Surgery" },
                    new Specialty { Name = "Dermatology" });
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
                Title = "Vet.",
                Bio = "10 years of experience in small animal medicine and surgery.",
                Specialties = specialties.Where(s => s.Name is "Small Animals" or "Surgery").ToList(),
                Services = services.Where(s => s.Name is "General Examination" or "Vaccination" or "Spaying and Neutering").ToList()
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
                Title = "Specialist Vet.",
                Bio = "Specialist in exotic animals and dermatology.",
                Specialties = specialties.Where(s => s.Name is "Exotic Animals" or "Dermatology").ToList(),
                Services = services.Where(s => s.Name is "General Examination" or "Dental Cleaning" or "Grooming").ToList()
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
        private static async Task SeedMemberAsync(
            ApplicationDbContext db, UserManager<ApplicationUser> userManager, IPhotoStorage photos, IWebHostEnvironment env)
        {
            // Only the first time. Otherwise a deleted Pamuk would come back at the next start.
            if (await userManager.FindByEmailAsync("uye@vetclinic.com") is not null) return;

            var member = await CreateUserAsync(userManager, "uye@vetclinic.com", "uye123", "Sample Member", Roles.Member);

            var today = DateOnly.FromDateTime(DateTime.Today);
            var pamuk = new Pet
            {
                OwnerId = member.Id,
                Name = "Pamuk",
                Species = "Cat",
                Breed = "Van Cat",
                BirthDate = today.AddYears(-2),
                WeightKg = 4.2m
            };
            pamuk.Vaccinations.Add(new Vaccination
            {
                VaccineName = "Combination Vaccine",
                DateGiven = today.AddMonths(-11),
                NextDoseDate = today.AddMonths(1)
            });
            pamuk.Vaccinations.Add(new Vaccination
            {
                VaccineName = "Rabies Vaccine",
                DateGiven = today.AddMonths(-6),
                NextDoseDate = today.AddMonths(6)
            });

            // Pamuk's photo (Data/SeedPhotos/pamuk.jpg, from Unsplash) is copied like an uploaded photo.
            var samplePhoto = Path.Combine(env.ContentRootPath, "Data", "SeedPhotos", "pamuk.jpg");
            if (File.Exists(samplePhoto))
                pamuk.PhotoPath = photos.SaveCopy(samplePhoto);

            db.Pets.Add(pamuk);
            await db.SaveChangesAsync();
        }
    }
}
