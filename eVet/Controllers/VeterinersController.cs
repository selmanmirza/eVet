using eVet.Data;
using eVet.Models;
using eVet.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eVet.Controllers;

[Authorize(Roles="Admin")]
public class VeterinersController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinersController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {

        var veterinerler = await _context.Veterinerler
        .Include(v => v.User)
        .ToListAsync();

        return View(veterinerler);
    }

    [HttpGet]
    public async Task<IActionResult> Create ()
    {
        ViewBag.Servisler = await _context.Servisler.ToListAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerCreateViewModel model)
    {
        if(!ModelState.IsValid)
        {
            ViewBag.Servisler = await _context.Servisler.ToListAsync();
            return View(model);
        }

        var user = new ApplicationUser
        {
        UserName = model.Email,
        Email = model.Email,
        Ad = model.Ad,
        Soyad = model.Soyad
        };

        var result = await _userManager.CreateAsync(user, model.Password);

        if (!result.Succeeded)
        {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        ViewBag.Servisler = await _context.Servisler.ToListAsync();
        return View(model);
        }

        await _userManager.AddToRoleAsync(user, "Veteriner");


        var veteriner = new Veteriner
        {
        UserId = user.Id,
        UzmanlikAlani = model.UzmanlikAlani,
        Biyografi = model.Biyografi
        };

        _context.Veterinerler.Add(veteriner);
        await _context.SaveChangesAsync();

        if (model.SeciliServisIdleri != null && model.SeciliServisIdleri.Any())
        {
        foreach (var servisId in model.SeciliServisIdleri)
        {
            _context.VeterinerServis.Add(new VeterinerService
            {
                VeterinerId = veteriner.Id,
                ServiceId = servisId
            });
        }

        await _context.SaveChangesAsync();
        }

        return RedirectToAction("Index");
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var veteriner = await _context.Veterinerler.Include(v => v.User).FirstOrDefaultAsync(v => v.Id == id);
        if(veteriner==null) return NotFound();

        var mevcutServisler = await _context.VeterinerServis.Where(vs=>vs.VeterinerId == id).Select(vs=> vs.ServiceId).ToListAsync();

        var model = new VeterinerEditViewModel
        {

        Id = veteriner.Id,
        Ad = veteriner.User?.Ad ?? string.Empty,
        Soyad = veteriner.User?.Soyad ?? string.Empty,
        UzmanlikAlani = veteriner.UzmanlikAlani,
        Biyografi = veteriner.Biyografi,
        SeciliServisIdleri = mevcutServisler

        };

        ViewBag.Servisler = await _context.Servisler.ToListAsync();

        return View(model);

    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(VeterinerEditViewModel model)
    {
        if(!ModelState.IsValid)
        {
            ViewBag.Servisler = await _context.Servisler.ToListAsync();
            return View(model);
        }

        var veteriner = await _context.Veterinerler.Include(v => v.User).FirstOrDefaultAsync(v => v.Id == model.Id);
        if(veteriner==null) return NotFound();

        veteriner.UzmanlikAlani = model.UzmanlikAlani;
        veteriner.Biyografi = model.Biyografi;

        if(veteriner.User != null)
        {
            veteriner.User.Ad=model.Ad;
            veteriner.User.Soyad=model.Soyad;
        }

        var eskiServisler = _context.VeterinerServis.Where(vs=> vs.VeterinerId == veteriner.Id);
        _context.VeterinerServis.RemoveRange(eskiServisler);

        if(model.SeciliServisIdleri != null && model.SeciliServisIdleri.Any())
        {
            foreach(var servisId in model.SeciliServisIdleri)
            {
                _context.VeterinerServis.Add(new VeterinerService
                {
                    VeterinerId=veteriner.Id,
                    ServiceId=servisId
                });
            }
        }

        await _context.SaveChangesAsync();
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var veteriner = await _context.Veterinerler.Include(v => v.User).FirstOrDefaultAsync(v => v.Id == id);
        if(veteriner==null) return NotFound();

        var eskiServisler = _context.VeterinerServis.Where(vs=> vs.VeterinerId == veteriner.Id);
        _context.VeterinerServis.RemoveRange(eskiServisler);

        _context.Veterinerler.Remove(veteriner);
        await _context.SaveChangesAsync();

        if (veteriner.User != null) { await _userManager.DeleteAsync(veteriner.User); }
        return RedirectToAction("Index");
    }

    
}