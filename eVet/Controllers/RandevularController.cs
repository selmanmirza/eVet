using eVet.Data;
using eVet.Models;
using eVet.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eVet.Controllers;

public class RandevularController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public RandevularController (ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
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

        if (model.Tarih.ToDateTime(model.BaslangicSaati) < DateTime.Now)
        {
            ModelState.AddModelError("", "Geçmiş bir tarih veya saate randevu alamazsınız.");
            await DropdownlariDoldur(userId);
            return View(model);
        }

        var pet = await _context.Hayvanlar.FirstOrDefaultAsync(p => p.Id == model.PetId);
        if (pet == null || (!User.IsInRole("Admin") && pet.OwnerId != userId))
        {
            ModelState.AddModelError("PetId", "Geçersiz evcil hayvan seçimi.");
            await DropdownlariDoldur(userId);
            return View(model);
        }

        var hizmetVeriyorMu = await _context.VeterinerServis
            .AnyAsync(vs => vs.VeterinerId == model.VeterinerId && vs.ServiceId == model.ServiceId);
        if (!hizmetVeriyorMu)
        {
            ModelState.AddModelError("ServiceId", "Seçilen veteriner bu hizmeti vermemektedir.");
            await DropdownlariDoldur(userId);
            return View(model);
        }

        var servis = await _context.Servisler.FirstOrDefaultAsync(s => s.Id == model.ServiceId);
        if (servis == null)
        {
            ModelState.AddModelError("ServiceId", "Seçilen hizmet bulunamadı.");
            await DropdownlariDoldur(userId);
            return View(model);
        }

        var bitisSaati = model.BaslangicSaati.AddMinutes(servis.SureDakika);
        if (bitisSaati <= model.BaslangicSaati)
        {
            ModelState.AddModelError("BaslangicSaati", "Randevu bitiş saati gün sonunu aşamaz.");
            await DropdownlariDoldur(userId);
            return View(model);
        }

        var musaitGun = await _context.Musaitlik.Where(m=> m.VeterinerId == model.VeterinerId && m.Gun == model.Tarih.DayOfWeek).ToListAsync();
        var musaitMi = musaitGun.Any(m=> m.BaslangicSaati <= model.BaslangicSaati && m.BitisSaati >= bitisSaati);

        if(!musaitMi)
        {
            ModelState.AddModelError("", "Seçilen veteriner bu gün ve saat aralığında çalışmıyor.");
            await DropdownlariDoldur(userId);
            return View(model);
        }


        var ayniGunRandevular = await _context.Randevular
            .Where(r => r.VeterinerId == model.VeterinerId
                        && r.Tarih == model.Tarih
                        && r.Durum != RandevuDurumu.Reddedildi)
            .ToListAsync();

        var cakismaVarMi = ayniGunRandevular.Any(r =>
            model.BaslangicSaati < r.BitisSaati && r.BaslangicSaati < bitisSaati);

        if (cakismaVarMi)
        {
            ModelState.AddModelError("", "Seçilen veterinerin bu saat aralığında başka bir randevusu bulunmaktadır.");
            await DropdownlariDoldur(userId);
            return View(model);
        }

        var randevu = new Randevular
        {
            PetId = model.PetId,
            VeterinerId = model.VeterinerId,
            ServiceId = model.ServiceId,
            Tarih = model.Tarih,
            BaslangicSaati = model.BaslangicSaati,
            BitisSaati = bitisSaati,
            Ucret = servis.Ucret,
            Durum = RandevuDurumu.Bekliyor
        };

        _context.Randevular.Add(randevu);
        await _context.SaveChangesAsync();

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