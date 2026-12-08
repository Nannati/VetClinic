using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetClinic.Models;

namespace VetClinic.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : IdentityDbContext<ApplicationUser>(options)
    {
        public DbSet<Clinic> Clinics => Set<Clinic>();
        public DbSet<ClinicWorkingHour> ClinicWorkingHours => Set<ClinicWorkingHour>();
        public DbSet<ClinicService> ClinicServices => Set<ClinicService>();
        public DbSet<Specialty> Specialties => Set<Specialty>();
        public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
        public DbSet<VetAvailability> VetAvailabilities => Set<VetAvailability>();
        public DbSet<Pet> Pets => Set<Pet>();
        public DbSet<Vaccination> Vaccinations => Set<Vaccination>();
        public DbSet<Appointment> Appointments => Set<Appointment>();
        public DbSet<ExaminationNote> ExaminationNotes => Set<ExaminationNote>();
        public DbSet<ApiToken> ApiTokens => Set<ApiToken>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            // Creates the Identity tables (users, roles...). Must be called first.
            base.OnModelCreating(builder);

            // Money and weight columns: fixed precision instead of SQL Server's default.
            builder.Entity<ClinicService>().Property(s => s.Price).HasPrecision(10, 2);
            builder.Entity<Appointment>().Property(a => a.Price).HasPrecision(10, 2);
            builder.Entity<Pet>().Property(p => p.WeightKg).HasPrecision(6, 2);

            // Many-to-many join tables (EF Core creates them automatically).
            builder.Entity<Veterinarian>()
                .HasMany(v => v.Specialties)
                .WithMany(s => s.Veterinarians)
                .UsingEntity(j => j.ToTable("VeterinarianSpecialties"));

            builder.Entity<Veterinarian>()
                .HasMany(v => v.Services)
                .WithMany(s => s.Veterinarians)
                .UsingEntity(j => j.ToTable("VeterinarianServices"));

            // One login account belongs to at most one vet profile.
            builder.Entity<Veterinarian>()
                .HasOne(v => v.User)
                .WithMany()
                .HasForeignKey(v => v.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.Entity<Veterinarian>().HasIndex(v => v.UserId).IsUnique();

            builder.Entity<Pet>()
                .HasOne(p => p.Owner)
                .WithMany(u => u.Pets)
                .HasForeignKey(p => p.OwnerId)
                .OnDelete(DeleteBehavior.Cascade);

            // Appointments keep their history: deleting a pet, vet or service that still
            // has appointments is blocked (SQL Server also forbids multiple cascade paths here).
            builder.Entity<Appointment>(a =>
            {
                a.HasOne(x => x.Pet).WithMany(p => p.Appointments)
                    .HasForeignKey(x => x.PetId).OnDelete(DeleteBehavior.Restrict);
                a.HasOne(x => x.Veterinarian).WithMany(v => v.Appointments)
                    .HasForeignKey(x => x.VeterinarianId).OnDelete(DeleteBehavior.Restrict);
                a.HasOne(x => x.ClinicService).WithMany()
                    .HasForeignKey(x => x.ClinicServiceId).OnDelete(DeleteBehavior.Restrict);

                // Speeds up the overlap check: "this vet's appointments around this time".
                a.HasIndex(x => new { x.VeterinarianId, x.StartTime });
            });

            // One examination note per appointment.
            builder.Entity<ExaminationNote>()
                .HasOne(n => n.Appointment)
                .WithOne(a => a.ExaminationNote)
                .HasForeignKey<ExaminationNote>(n => n.AppointmentId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.Entity<ExaminationNote>().HasIndex(n => n.AppointmentId).IsUnique();

            // Tokens are looked up by their hash on every API/MCP request, so the hash is indexed.
            // Deleting a user deletes their tokens.
            builder.Entity<ApiToken>().HasIndex(t => t.TokenHash).IsUnique();
            builder.Entity<ApiToken>()
                .HasOne(t => t.User)
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Store the status as text ("Pending", "Approved"...) so the database is readable.
            builder.Entity<Appointment>().Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
        }
    }
}
