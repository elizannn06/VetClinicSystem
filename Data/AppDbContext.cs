using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Models;

namespace VetClinicSystem.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<ClinicSettings> ClinicSettings => Set<ClinicSettings>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VeterinarianService> VeterinarianServices => Set<VeterinarianService>();
    public DbSet<VeterinarianAvailability> VeterinarianAvailabilities => Set<VeterinarianAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<VaccinationRecord> VaccinationRecords => Set<VaccinationRecord>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // Identity tablolarını kurar

        // Çoktan çoğa: bileşik anahtar
        builder.Entity<VeterinarianService>()
            .HasKey(vs => new { vs.VeterinarianId, vs.ServiceId });

        builder.Entity<VeterinarianService>()
            .HasOne(vs => vs.Veterinarian).WithMany(v => v.VeterinarianServices)
            .HasForeignKey(vs => vs.VeterinarianId).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<VeterinarianService>()
            .HasOne(vs => vs.Service).WithMany(s => s.VeterinarianServices)
            .HasForeignKey(vs => vs.ServiceId).OnDelete(DeleteBehavior.Cascade);

        // Müsaitlik ve aşı kayıtları üst kaydıyla birlikte silinir
        builder.Entity<VeterinarianAvailability>()
            .HasOne(a => a.Veterinarian).WithMany(v => v.Availabilities)
            .HasForeignKey(a => a.VeterinarianId).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<VaccinationRecord>()
            .HasOne(v => v.Pet).WithMany(p => p.VaccinationRecords)
            .HasForeignKey(v => v.PetId).OnDelete(DeleteBehavior.Cascade);

        // Randevu geçmişi korunur: bağlı kayıt varken silmeye izin verilmez
        builder.Entity<Appointment>()
            .HasOne(a => a.Pet).WithMany(p => p.Appointments)
            .HasForeignKey(a => a.PetId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>()
            .HasOne(a => a.Service).WithMany()
            .HasForeignKey(a => a.ServiceId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>()
            .HasOne(a => a.Veterinarian).WithMany(v => v.Appointments)
            .HasForeignKey(a => a.VeterinarianId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Pet>()
            .HasOne(p => p.Owner).WithMany()
            .HasForeignKey(p => p.OwnerId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Veterinarian>()
            .HasOne(v => v.ApplicationUser).WithMany()
            .HasForeignKey(v => v.ApplicationUserId).OnDelete(DeleteBehavior.Restrict);

        // SQLite decimal toplamayı (Sum) desteklemediği için double olarak saklanır
        builder.Entity<Service>().Property(s => s.Price).HasConversion<double>();
        builder.Entity<Appointment>().Property(a => a.Price).HasConversion<double>();
        builder.Entity<Pet>().Property(p => p.Weight).HasConversion<double>();

        // Durum veritabanında okunur metin olarak tutulur
        builder.Entity<Appointment>().Property(a => a.Status).HasConversion<string>().HasMaxLength(20);

        // Tek klinik: sabit Id=1 ile ilk ayar satırı
        builder.Entity<ClinicSettings>().HasData(new ClinicSettings { Id = 1 });
    }
}