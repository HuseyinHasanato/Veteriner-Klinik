using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;
namespace VeterinerKlinik.Data;
public class AppDbContext(DbContextOptions<AppDbContext> options):IdentityDbContext<ApplicationUser>(options) {
 public DbSet<Clinic> Clinics=>Set<Clinic>(); public DbSet<Vet> Vets=>Set<Vet>(); public DbSet<ClinicService> ClinicServices=>Set<ClinicService>(); public DbSet<Pet> Pets=>Set<Pet>(); public DbSet<Vaccination> Vaccinations=>Set<Vaccination>(); public DbSet<Appointment> Appointments=>Set<Appointment>();
 protected override void OnModelCreating(ModelBuilder b){base.OnModelCreating(b); b.Entity<Appointment>().HasOne(x=>x.Pet).WithMany().HasForeignKey(x=>x.PetId).OnDelete(DeleteBehavior.Restrict); b.Entity<Appointment>().HasOne(x=>x.Vet).WithMany().HasForeignKey(x=>x.VetId).OnDelete(DeleteBehavior.Restrict); b.Entity<Appointment>().HasOne(x=>x.ClinicService).WithMany().HasForeignKey(x=>x.ClinicServiceId).OnDelete(DeleteBehavior.Restrict); b.Entity<Pet>().HasOne(x=>x.Owner).WithMany().HasForeignKey(x=>x.OwnerId).OnDelete(DeleteBehavior.Cascade); }
}
