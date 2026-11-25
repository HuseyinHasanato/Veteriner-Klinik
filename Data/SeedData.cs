using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data;

public static class SeedData
{
    private const string AdminEmail = "G211210581@sakarya.edu.tr";
    private const string LegacyAdminEmail = "ogrencinumarasi@sakarya.edu.tr";
    private const string InitialAdminPassword = "sau";

    public static async Task Initialize(IServiceProvider serviceProvider)
    {
        var db = serviceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();

        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { "Admin", "Veteriner", "Üye" })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole(role));
                if (!roleResult.Succeeded)
                    throw new InvalidOperationException("Rol oluşturulamadı: " + string.Join("; ", roleResult.Errors.Select(e => e.Description)));
            }
        }

        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await userManager.FindByEmailAsync(AdminEmail);

        // Önceki ZIP sürümündeki geçici yönetici hesabı varsa gerçek öğrenci e-postasına dönüştür.
        if (admin is null)
        {
            admin = await userManager.FindByEmailAsync(LegacyAdminEmail);
            if (admin is not null)
            {
                admin.UserName = AdminEmail;
                admin.Email = AdminEmail;
                admin.EmailConfirmed = true;
                var updateResult = await userManager.UpdateAsync(admin);
                if (!updateResult.Succeeded)
                    throw new InvalidOperationException("Yönetici e-postası güncellenemedi: " + string.Join("; ", updateResult.Errors.Select(e => e.Description)));

                if (await userManager.HasPasswordAsync(admin))
                {
                    var token = await userManager.GeneratePasswordResetTokenAsync(admin);
                    var resetResult = await userManager.ResetPasswordAsync(admin, token, InitialAdminPassword);
                    if (!resetResult.Succeeded)
                        throw new InvalidOperationException("Yönetici başlangıç şifresi ayarlanamadı: " + string.Join("; ", resetResult.Errors.Select(e => e.Description)));
                }
                else
                {
                    var addPasswordResult = await userManager.AddPasswordAsync(admin, InitialAdminPassword);
                    if (!addPasswordResult.Succeeded)
                        throw new InvalidOperationException("Yönetici şifresi oluşturulamadı: " + string.Join("; ", addPasswordResult.Errors.Select(e => e.Description)));
                }
            }
            else
            {
                admin = new ApplicationUser
                {
                    UserName = AdminEmail,
                    Email = AdminEmail,
                    FullName = "G211210581 - Sistem Yöneticisi",
                    EmailConfirmed = true
                };
                var createResult = await userManager.CreateAsync(admin, InitialAdminPassword);
                if (!createResult.Succeeded)
                    throw new InvalidOperationException("Yönetici hesabı oluşturulamadı: " + string.Join("; ", createResult.Errors.Select(e => e.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(admin, "Admin"))
        {
            var addRoleResult = await userManager.AddToRoleAsync(admin, "Admin");
            if (!addRoleResult.Succeeded)
                throw new InvalidOperationException("Yönetici rolü atanamadı: " + string.Join("; ", addRoleResult.Errors.Select(e => e.Description)));
        }

        if (!await db.Clinics.AnyAsync())
            db.Clinics.Add(new Clinic());

        if (!await db.ClinicServices.AnyAsync())
        {
            db.ClinicServices.AddRange(
                new ClinicService { Name = "Genel Muayene", DurationMinutes = 30, Price = 500 },
                new ClinicService { Name = "Aşı", DurationMinutes = 20, Price = 350 },
                new ClinicService { Name = "Diş Bakımı", DurationMinutes = 45, Price = 900 },
                new ClinicService { Name = "Tıraş ve Bakım", DurationMinutes = 60, Price = 700 });
        }

        await db.SaveChangesAsync();
    }
}
