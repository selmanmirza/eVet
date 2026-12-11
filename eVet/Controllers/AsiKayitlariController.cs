using eVet.Data;
using eVet.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eVet.Controllers;

[Authorize]
public class AsiKayitlariController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public AsiKayitlariController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var sorgu = _context.AsiKayitlar.Include(a=> a.Pet).ThenInclude(p=> p!.Owner).AsQueryable();

        if(!User.IsInRole("Admin")&& !User.IsInRole("Veteriner"))
        {
            var userId = _userManager.GetUserId(User);
            sorgu = sorgu.Where(a=> a.Pet!.OwnerId == userId);
        } 

        var liste = await sorgu.OrderByDescending(a=> a.YapildigiTarih).ToListAsync();

        return View(liste);
    }

    [HttpGet]
    [Authorize(Roles="Admin,Veteriner")]
    public async Task<IActionResult> Create()
    {
        ViewBag.Petler = await _context.Hayvanlar.Include(p=> p.Owner).ToListAsync();

        return View(new AsiKayitlari {YapildigiTarih = DateOnly.FromDateTime(DateTime.Today)});
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles="Admin,Veteriner")]
    public async Task<IActionResult> Create(AsiKayitlari model)
    {
        if(model.SonrakiDozTarihi.HasValue && model.SonrakiDozTarihi.Value <= model.YapildigiTarih)
        {
            ModelState.AddModelError("SonrakiDozTarihi", "Sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.");
        }

        if(!ModelState.IsValid)
        {
            ViewBag.Petler = await _context.Hayvanlar.Include(p=> p.Owner).ToListAsync();
            return View(model);
        }

        _context.AsiKayitlar.Add(model);
        await _context.SaveChangesAsync();
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles="Admin,Veteriner")]
    public async Task<IActionResult> Delete(int id)
    {
        var asi = await _context.AsiKayitlar.FirstOrDefaultAsync(a=> a.Id == id);

        if(asi == null) return NotFound();

        _context.AsiKayitlar.Remove(asi);
        await _context.SaveChangesAsync();
        return RedirectToAction("Index");
    }

    
}