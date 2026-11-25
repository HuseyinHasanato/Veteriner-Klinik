using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController(AppDbContext db, UserManager<ApplicationUser> users) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Users = await db.Users.CountAsync();
        ViewBag.Pets = await db.Pets.CountAsync();
        ViewBag.Appointments = await db.Appointments.CountAsync();
        ViewBag.Pending = await db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending);
        return View();
    }

    public async Task<IActionResult> Services() => View(await db.ClinicServices.OrderBy(s => s.Name).ToListAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveService(ClinicService service)
    {
        if (!ModelState.IsValid) { TempData["Error"] = "Hizmet bilgilerini kontrol edin."; return RedirectToAction(nameof(Services)); }
        if (service.Id == 0) db.ClinicServices.Add(service);
        else
        {
            var current = await db.ClinicServices.FindAsync(service.Id);
            if (current is null) return NotFound();
            current.Name = service.Name; current.DurationMinutes = service.DurationMinutes;
            current.Price = service.Price; current.IsActive = service.IsActive;
        }
        await db.SaveChangesAsync();
        TempData["Success"] = "Hizmet kaydedildi.";
        return RedirectToAction(nameof(Services));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteService(int id)
    {
        var service = await db.ClinicServices.FindAsync(id);
        if (service is null) return NotFound();
        if (await db.Appointments.AnyAsync(a => a.ClinicServiceId == id)) service.IsActive = false;
        else db.ClinicServices.Remove(service);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Services));
    }

    public async Task<IActionResult> Vets() => View(await db.Vets.OrderBy(v => v.FullName).ToListAsync());

    // New vet: create Identity login and Vet profile together. Existing member account can be promoted.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveVet(Vet vet, string? password)
    {
        if (string.IsNullOrWhiteSpace(vet.FullName) || string.IsNullOrWhiteSpace(vet.Email) || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(vet.Email))
        {
            TempData["Error"] = "Ad soyad ve geçerli e-posta zorunludur.";
            return RedirectToAction(nameof(Vets));
        }
        var days = (vet.AvailableDays ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (days.Length == 0 || days.Any(d => !int.TryParse(d, out var n) || n < 0 || n > 6) || vet.StartTime >= vet.EndTime)
        {
            TempData["Error"] = "Çalışma günleri 0-6 arasında olmalı ve başlangıç saati bitişten önce olmalıdır.";
            return RedirectToAction(nameof(Vets));
        }

        if (vet.Id == 0)
        {
            var existingVet = await db.Vets.AnyAsync(v => v.Email == vet.Email);
            if (existingVet) { TempData["Error"] = "Bu e-posta zaten bir veteriner kaydında kullanılıyor."; return RedirectToAction(nameof(Vets)); }

            var account = await users.FindByEmailAsync(vet.Email);
            if (account is null)
            {
                if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
                { TempData["Error"] = "Yeni veteriner hesabı için en az 6 karakterli bir parola girin."; return RedirectToAction(nameof(Vets)); }
                account = new ApplicationUser { UserName = vet.Email, Email = vet.Email, FullName = vet.FullName, EmailConfirmed = true };
                var create = await users.CreateAsync(account, password);
                if (!create.Succeeded) { TempData["Error"] = string.Join(" ", create.Errors.Select(e => e.Description)); return RedirectToAction(nameof(Vets)); }
            }
            else
            {
                // An existing member can be promoted without changing their password.
                account.FullName = vet.FullName;
                var update = await users.UpdateAsync(account);
                if (!update.Succeeded) { TempData["Error"] = string.Join(" ", update.Errors.Select(e => e.Description)); return RedirectToAction(nameof(Vets)); }
            }

            if (await users.IsInRoleAsync(account, "Admin"))
            { TempData["Error"] = "Yönetici hesabı veteriner hesabına dönüştürülemez."; return RedirectToAction(nameof(Vets)); }
            if (!await users.IsInRoleAsync(account, "Veteriner"))
            {
                var role = await users.AddToRoleAsync(account, "Veteriner");
                if (!role.Succeeded) { TempData["Error"] = string.Join(" ", role.Errors.Select(e => e.Description)); return RedirectToAction(nameof(Vets)); }
            }
            vet.UserId = account.Id;
            vet.Email = account.Email!;
            vet.FullName = account.FullName;
            db.Vets.Add(vet);
        }
        else
        {
            var current = await db.Vets.FirstOrDefaultAsync(v => v.Id == vet.Id);
            if (current is null) return NotFound();
            if (!string.Equals(current.Email, vet.Email, StringComparison.OrdinalIgnoreCase))
            { TempData["Error"] = "Bağlı hesabın e-postası bu ekrandan değiştirilemez. Yeni hesap bağlantısı için destekleyici işlem gerekir."; return RedirectToAction(nameof(Vets)); }
            current.FullName = vet.FullName; current.Specialty = vet.Specialty;
            current.AvailableDays = string.Join(',', days); current.StartTime = vet.StartTime;
            current.EndTime = vet.EndTime; current.IsActive = vet.IsActive;
            if (current.UserId is not null)
            {
                var account = await users.FindByIdAsync(current.UserId);
                if (account is not null) { account.FullName = vet.FullName; await users.UpdateAsync(account); }
            }
        }
        await db.SaveChangesAsync();
        TempData["Success"] = vet.Id == 0 ? "Veteriner profili ve Veteriner giriş hesabı oluşturuldu." : "Veteriner bilgileri güncellendi.";
        return RedirectToAction(nameof(Vets));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteVet(int id)
    {
        var vet = await db.Vets.FindAsync(id);
        if (vet is null) return NotFound();
        // Keep historical appointment references; deactivate rather than hard-delete.
        vet.IsActive = false;
        await db.SaveChangesAsync();
        TempData["Success"] = "Veteriner pasifleştirildi; geçmiş randevular korundu.";
        return RedirectToAction(nameof(Vets));
    }
}
