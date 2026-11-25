using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Mvc; using Microsoft.EntityFrameworkCore; using System.Security.Claims; using VeterinerKlinik.Data; using VeterinerKlinik.Models;
namespace VeterinerKlinik.Controllers;
[Authorize] public class PetsController(AppDbContext db):Controller{
 public async Task<IActionResult> Index()=>View(await Owned().ToListAsync());
 public IActionResult Create()=>View(new Pet());
 [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Create(Pet p){if(!ModelState.IsValid)return View(p);p.OwnerId=User.FindFirstValue(ClaimTypes.NameIdentifier)!;db.Pets.Add(p);await db.SaveChangesAsync();return RedirectToAction(nameof(Index));}
 public async Task<IActionResult> Edit(int id){var p=await Owned().FirstOrDefaultAsync(x=>x.Id==id);return p==null?NotFound():View(p);}
 [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Edit(int id,Pet p){var old=await Owned().FirstOrDefaultAsync(x=>x.Id==id);if(old==null)return NotFound();if(!ModelState.IsValid)return View(p);old.Name=p.Name;old.Species=p.Species;old.Breed=p.Breed;old.BirthDate=p.BirthDate;old.WeightKg=p.WeightKg;await db.SaveChangesAsync();return RedirectToAction(nameof(Index));}
 public async Task<IActionResult> Delete(int id){var p=await Owned().FirstOrDefaultAsync(x=>x.Id==id);return p==null?NotFound():View(p);}
 [HttpPost,ActionName("Delete"),ValidateAntiForgeryToken] public async Task<IActionResult> DeleteConfirmed(int id){var p=await Owned().FirstOrDefaultAsync(x=>x.Id==id);if(p==null)return NotFound();db.Pets.Remove(p);await db.SaveChangesAsync();return RedirectToAction(nameof(Index));}
 private IQueryable<Pet> Owned()=>User.IsInRole("Admin")?db.Pets:db.Pets.Where(p=>p.OwnerId==User.FindFirstValue(ClaimTypes.NameIdentifier));
}
