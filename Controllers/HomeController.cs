using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using VeterinerKlinik.Data;

namespace VeterinerKlinik.Controllers;

public class HomeController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Pets = await db.Pets.CountAsync();
        ViewBag.Vets = await db.Vets.CountAsync();
        ViewBag.Appointments = await db.Appointments.CountAsync();
        ViewBag.Services = await db.ClinicServices.CountAsync();

        if (User.Identity?.IsAuthenticated == true && User.IsInRole("Veteriner"))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var vetName = await db.Vets
                .Where(v => v.UserId == userId && v.IsActive)
                .Select(v => v.FullName)
                .FirstOrDefaultAsync();

            ViewBag.VetDisplayName = string.IsNullOrWhiteSpace(vetName)
                ? User.Identity?.Name
                : vetName;
        }

        return View();
    }

    public IActionResult Error() => View();
}
