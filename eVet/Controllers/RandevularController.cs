using eVet.Data;
using eVet.Models;
using eVet.DTOs;
using eVet.Services;
using eVet.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eVet.Controllers;

[Authorize]
public class RandevularController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IKlinikService _klinikService;

    public RandevularController (ApplicationDbContext context, UserManager<ApplicationUser> userManager, IKlinikService klinikService)
    {
        _klinikService = klinikService;
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);

        var sorgu = _context.Randevular.Include(r=> r.Pet).ThenInclude(p=> p!.Owner).Include(r=> r.Veteriner)
                    .ThenInclude(v=> v!.User).Include(r=> r.Service).AsQueryable();

        if(User.IsInRole("Veteriner") && !User.IsInRole("Admin"))
        {                                   
            sorgu = sorgu.Where(r=> r.Veteriner!.UserId == userId);
        }
        else if(!User.IsInRole("Admin"))
        {
            sorgu = sorgu.Where(r => r.Pet!.OwnerId == userId);
        }

        var randevular = await sorgu
            .OrderByDescending(r => r.Tarih)
            .ThenBy(r => r.BaslangicSaati)
            .ToListAsync(); 

        return View(randevular);
    }

    [HttpGet]
    [Authorize(Roles = "Kisi,Admin")]
    public async Task<IActionResult> Create()
    {
        var userId = _userManager.GetUserId(User)!;
        await DropdownlariDoldur(userId);
        return View(new RandevuCreateViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Kisi,Admin")]
    public async Task<IActionResult> Create(RandevuCreateViewModel model)
    {
        var userId = _userManager.GetUserId(User)!;

        if (!ModelState.IsValid)
        {
            await DropdownlariDoldur(userId);
            return View(model);
        }

        var istek = new RandevuOlusturIstekDto
        {
        PetId = model.PetId,
        VeterinerId = model.VeterinerId,
        ServiceId = model.ServiceId,
        Tarih = model.Tarih,
        BaslangicSaati = model.BaslangicSaati
        };

        var sonuc = await _klinikService.RandevuOlusturAsync(istek, userId, User.IsInRole("Admin"));

        if (!sonuc.Basarili)
        {
        ModelState.AddModelError(sonuc.HataAlani ?? "", sonuc.HataMesaji ?? "Randevu oluşturulamadı.");
        await DropdownlariDoldur(userId);
        return View(model);
        }

        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> DurumGuncelle(int id, RandevuDurumu yeniDurum, string? muayeneNotu)
    {
        var userId = _userManager.GetUserId(User);
        var randevu = await _context.Randevular
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu == null) return NotFound();

        if (!User.IsInRole("Admin") && randevu.Veteriner?.UserId != userId)
            return Forbid();

        randevu.Durum = yeniDurum;
        if (!string.IsNullOrWhiteSpace(muayeneNotu))
            randevu.MuayeneNotu = muayeneNotu;

        await _context.SaveChangesAsync();
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IptalEt(int id)
    {
        var userId = _userManager.GetUserId(User);
        var randevu = await _context.Randevular
            .Include(r => r.Pet)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu == null) return NotFound();

        if (!User.IsInRole("Admin"))
        {
            if (randevu.Pet?.OwnerId != userId) return Forbid();
            if (randevu.Durum != RandevuDurumu.Bekliyor) return RedirectToAction("Index");
        }

        _context.Randevular.Remove(randevu);
        await _context.SaveChangesAsync();

        return RedirectToAction("Index");
    }

    private async Task DropdownlariDoldur(string userId)
    {
        ViewBag.Petler = User.IsInRole("Admin")
            ? await _context.Hayvanlar.Include(p => p.Owner).ToListAsync()
            : await _context.Hayvanlar.Where(p => p.OwnerId == userId).ToListAsync();

        ViewBag.Veterinerler = await _context.Veterinerler
            .Include(v => v.User)
            .ToListAsync();

        ViewBag.Servisler = await _context.Servisler.ToListAsync();
    }
}