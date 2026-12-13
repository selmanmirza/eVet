using System.Diagnostics;
using eVet.Data;
using eVet.Models;
using eVet.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eVet.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public HomeController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var vm = new DashboardViewModel
        {
            GirisYapildiMi = User.Identity?.IsAuthenticated == true,
            VeterinerSayisi = await _context.Veterinerler.CountAsync(),
            HizmetSayisi = await _context.Servisler.CountAsync()
        };

        if (!vm.GirisYapildiMi)
        {
            vm.Hizmetler = await _context.Servisler
                .OrderBy(s => s.Ad)
                .Take(6)
                .ToListAsync();
            vm.ToplamPetSayisi = await _context.Hayvanlar.CountAsync();
            return View(vm);
        }

        var user = await _userManager.GetUserAsync(User);
        var userId = user?.Id;
        var adminMi = User.IsInRole("Admin");
        var vetMi = User.IsInRole("Veteriner") && !adminMi;

        vm.Rol = adminMi ? "Admin" : (vetMi ? "Veteriner" : "Kisi");
        var adSoyad = $"{user?.Ad} {user?.Soyad}".Trim();
        vm.KullaniciAdSoyad = string.IsNullOrWhiteSpace(adSoyad)
            ? (User.Identity?.Name ?? "Kullanıcı")
            : adSoyad;

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var ikiHaftaSonra = bugun.AddDays(14);

        var randevuSorgu = _context.Randevular
            .Include(r => r.Pet).ThenInclude(p => p!.Owner)
            .Include(r => r.Veteriner).ThenInclude(v => v!.User)
            .Include(r => r.Service)
            .AsQueryable();

        if (vetMi)
            randevuSorgu = randevuSorgu.Where(r => r.Veteriner!.UserId == userId);
        else if (!adminMi)
            randevuSorgu = randevuSorgu.Where(r => r.Pet!.OwnerId == userId);

        var tumRandevular = await randevuSorgu
            .OrderByDescending(r => r.Tarih)
            .ThenBy(r => r.BaslangicSaati)
            .ToListAsync();

        var bugunkuRandevular = tumRandevular.Where(r => r.Tarih == bugun).ToList();
        vm.BugunkuRandevuSayisi = bugunkuRandevular.Count;
        vm.BekleyenRandevuSayisi = tumRandevular.Count(r => r.Durum == RandevuDurumu.Bekliyor);
        vm.OnaylananRandevuSayisi = tumRandevular.Count(r => r.Durum == RandevuDurumu.Onaylandi);
        vm.TamamlananRandevuSayisi = tumRandevular.Count(r => r.Durum == RandevuDurumu.Tamamlandi);

        vm.Randevular = bugunkuRandevular.Any()
            ? bugunkuRandevular
            : tumRandevular.Take(10).ToList();

        var petSorgu = _context.Hayvanlar.AsQueryable();
        if (!adminMi && !vetMi)
            petSorgu = petSorgu.Where(p => p.OwnerId == userId);

        var turler = await petSorgu.Select(p => p.Tur).ToListAsync();
        vm.ToplamPetSayisi = turler.Count;
        vm.KediSayisi = turler.Count(t => t != null && t.Contains("kedi", StringComparison.OrdinalIgnoreCase));
        vm.KopekSayisi = turler.Count(t => t != null && (
            t.Contains("köpek", StringComparison.OrdinalIgnoreCase) ||
            t.Contains("kopek", StringComparison.OrdinalIgnoreCase)));
        vm.DigerPetSayisi = vm.ToplamPetSayisi - vm.KediSayisi - vm.KopekSayisi;

        var asiSorgu = _context.AsiKayitlar
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Where(a => a.SonrakiDozTarihi != null)
            .AsQueryable();

        if (!adminMi && !vetMi)
            asiSorgu = asiSorgu.Where(a => a.Pet!.OwnerId == userId);

        var takipliAsilar = await asiSorgu.ToListAsync();

        vm.GecikenAsiSayisi = takipliAsilar.Count(a => a.SonrakiDozTarihi!.Value < bugun);
        vm.YaklasanAsiSayisi = takipliAsilar.Count(a =>
            a.SonrakiDozTarihi!.Value >= bugun && a.SonrakiDozTarihi!.Value <= ikiHaftaSonra);

        vm.YaklasanAsilar = takipliAsilar
            .Where(a => a.SonrakiDozTarihi!.Value <= ikiHaftaSonra)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Take(5)
            .ToList();

        if (vetMi)
            vm.AktifVardiyaSayisi = await _context.Musaitlik.CountAsync(m => m.Veteriner!.UserId == userId);
        else
            vm.AktifVardiyaSayisi = await _context.Musaitlik.CountAsync();

        return View(vm);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}