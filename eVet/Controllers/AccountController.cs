using eVet.Models;
using eVet.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace eVet.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;    //veritabanına rol atar, kullanıcı ekleme, kullanıcı arama gibi.
    private readonly SignInManager<ApplicationUser> _signInManager;

    public AccountController(UserManager<ApplicationUser> userManager,SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [HttpGet] // bos kayit ekrani getiriyo
    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]  // sahte form gelmesini engelliyor.
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if(!ModelState.IsValid) return View(model); // model cagirirsak girdiği bilgiler kutularda kalir 

        var yeniKisi = new ApplicationUser
        {
            UserName=model.Email,
            Email=model.Email,
            Ad=model.Ad,
            Soyad=model.Soyad,
        };
        var result = await _userManager.CreateAsync(yeniKisi,model.Password);

        if(result.Succeeded)
        {
        await _userManager.AddToRoleAsync(yeniKisi,"Kisi");   // await koymazsak kod oturumun açılmasını beklemeden ana sayfaya atlar
        await  _signInManager.SignInAsync(yeniKisi,isPersistent: false);   //giris ekranına göndermeden dogrudan oturum aç.

            return RedirectToAction("Index","Home");
        }
        else 
        {
            foreach (var hata in result.Errors)
            {
                ModelState.AddModelError(string.Empty, hata.Description);
            }
            return View(model);
        }       
    }

    [HttpGet]
    public IActionResult Login()
    {
    return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task <IActionResult> Login (LoginViewModel model)
    {
        if(!ModelState.IsValid) return View(model);

        var result = await _signInManager.PasswordSignInAsync(
            model.Email,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: false
        );

        if(result.Succeeded)
        {
            return RedirectToAction("Index","Home");
        }
        else
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
       await _signInManager.SignOutAsync();
       return RedirectToAction("Index","Home");
    }

    

}