using eVet.Data;
using eVet.Models;
using eVet.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eVet.Controllers;

[Authorize(Roles="Veteriner,Admin")]
public class MusaitlikController : Controller
{

    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public MusaitlikController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var musaitlik = _context.Musaitlik.Include(m=> m.Veteriner).ThenInclude(v=>v!.User).AsQueryable();

        if(!User.IsInRole("Admin"))
        {
            var userId = _userManager.GetUserId(User);
            musaitlik = musaitlik.Where(m=> m.Veteriner!.UserId == userId);
        }

        var liste = await musaitlik.OrderBy(m=> m.Gun).ThenBy(m=>m.BaslangicSaati).ToListAsync();
        return View(liste);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        if (User.IsInRole("Admin"))
        {
        ViewBag.Veterinerler = await _context.Veterinerler
            .Include(v => v.User)
            .ToListAsync();
        }

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VetMusaitlik model)
    {
        if(!User.IsInRole("Admin"))
        {
            var userId = _userManager.GetUserId(User);
            var vet = await _context.Veterinerler.FirstOrDefaultAsync(v=> v.UserId == userId);

            if(vet==null) return Forbid();

            model.VeterinerId = vet.Id;
            ModelState.Remove("VeterinerId");
        }
        else if(model.VeterinerId <= 0)
        {
            ModelState.AddModelError("VeterinerId", "Lütfen bir veteriner seçiniz.");
        }

        if (model.BitisSaati <= model.BaslangicSaati)
        {
        ModelState.AddModelError("", "Bitiş saati başlangıç saatinden büyük olmalıdır.");
        }

        else if(model.VeterinerId > 0)
        {
            var ayniGun = await _context.Musaitlik.Where(m=> m.VeterinerId == model.VeterinerId && m.Gun == model.Gun).ToListAsync();
            var cakismaVarMi = ayniGun.Any(m=> model.BaslangicSaati < m.BitisSaati && m.BaslangicSaati < model.BitisSaati);

            if(cakismaVarMi)
            {
            ModelState.AddModelError("", "Bu gün ve saat aralığında zaten tanımlı bir müsaitlik var.");
            }
            
        }

        if (!ModelState.IsValid)
        {
        if (User.IsInRole("Admin"))
        {
            ViewBag.Veterinerler = await _context.Veterinerler
                .Include(v => v.User)
                .ToListAsync();
        }

        return View(model);
        }

        _context.Musaitlik.Add(model);
        await _context.SaveChangesAsync();

        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var musait = await _context.Musaitlik.Include(m => m.Veteriner).FirstOrDefaultAsync(m=> m.Id == id);

        if(musait==null) return NotFound();

        var userId = _userManager.GetUserId(User);

        if(!User.IsInRole("Admin") && musait.Veteriner?.UserId != userId)
        {
            return Forbid();
        }

        _context.Musaitlik.Remove(musait);
        await _context.SaveChangesAsync();
        return RedirectToAction("Index");

    }
}