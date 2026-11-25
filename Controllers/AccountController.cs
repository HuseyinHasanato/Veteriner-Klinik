using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity; using Microsoft.AspNetCore.Mvc; using VeterinerKlinik.Models;
namespace VeterinerKlinik.Controllers;
public class AccountController(UserManager<ApplicationUser> users,SignInManager<ApplicationUser> signIn):Controller{
 [HttpGet] public IActionResult Login(string? returnUrl=null){ViewBag.ReturnUrl=returnUrl;return View();}
 [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Login(string email,string password,string? returnUrl=null){var r=await signIn.PasswordSignInAsync(email,password,false,false); if(r.Succeeded)return LocalRedirect(returnUrl??"/"); ModelState.AddModelError("","E-posta veya şifre hatalı.");return View();}
 [HttpGet] public IActionResult Register()=>View();
 [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Register(string fullName,string email,string password){if(string.IsNullOrWhiteSpace(fullName)||string.IsNullOrWhiteSpace(email)||password.Length<6){ModelState.AddModelError("","Bilgileri kontrol edin. Şifre en az 6 karakter olmalı.");return View();}var u=new ApplicationUser{UserName=email,Email=email,FullName=fullName};var r=await users.CreateAsync(u,password);if(r.Succeeded){await users.AddToRoleAsync(u,"Üye");await signIn.SignInAsync(u,false);return RedirectToAction("Index","Home");}foreach(var e in r.Errors)ModelState.AddModelError("",e.Description);return View();}
 [HttpPost,Authorize] public async Task<IActionResult> Logout(){await signIn.SignOutAsync();return RedirectToAction("Index","Home");}
 public IActionResult Denied()=>Content("Bu sayfaya erişim yetkiniz yok.");
}
