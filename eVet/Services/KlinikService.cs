using eVet.Data;
using eVet.DTOs;
using eVet.Models;
using Microsoft.EntityFrameworkCore;

namespace eVet.Services;

public class KlinikService : IKlinikService
{
    private readonly ApplicationDbContext _context;

    public KlinikService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceSonuc<RandevuDto>> RandevuOlusturAsync(
        RandevuOlusturIstekDto istek, string userId, bool adminMi)
    {
        if (istek.Tarih.ToDateTime(istek.BaslangicSaati) < DateTime.Now)
            return ServiceSonuc<RandevuDto>.Hata("Geçmiş bir tarih veya saate randevu alamazsınız.");

        var pet = await _context.Hayvanlar.FirstOrDefaultAsync(p => p.Id == istek.PetId);
        if (pet == null || (!adminMi && pet.OwnerId != userId))
            return ServiceSonuc<RandevuDto>.Hata("Geçersiz evcil hayvan seçimi.", "PetId");

        var veteriner = await _context.Veterinerler
            .Include(v => v.User)
            .FirstOrDefaultAsync(v => v.Id == istek.VeterinerId);
        if (veteriner == null)
            return ServiceSonuc<RandevuDto>.Hata("Seçilen veteriner bulunamadı.", "VeterinerId", bulunamadi: true);

        var servis = await _context.Servisler.FirstOrDefaultAsync(s => s.Id == istek.ServiceId);
        if (servis == null)
            return ServiceSonuc<RandevuDto>.Hata("Seçilen hizmet bulunamadı.", "ServiceId", bulunamadi: true);

        var hizmetVeriyorMu = await _context.VeterinerServis
            .AnyAsync(vs => vs.VeterinerId == istek.VeterinerId && vs.ServiceId == istek.ServiceId);
        if (!hizmetVeriyorMu)
            return ServiceSonuc<RandevuDto>.Hata("Seçilen veteriner bu hizmeti vermemektedir.", "ServiceId");

        var bitisSaati = istek.BaslangicSaati.AddMinutes(servis.SureDakika);
        if (bitisSaati <= istek.BaslangicSaati)
            return ServiceSonuc<RandevuDto>.Hata("Randevu bitiş saati gün sonunu aşamaz.", "BaslangicSaati");

        var musaitGun = await _context.Musaitlik
            .Where(m => m.VeterinerId == istek.VeterinerId && m.Gun == istek.Tarih.DayOfWeek)
            .ToListAsync();

        var musaitMi = musaitGun.Any(m =>
            m.BaslangicSaati <= istek.BaslangicSaati && m.BitisSaati >= bitisSaati);

        if (!musaitMi)
            return ServiceSonuc<RandevuDto>.Hata("Seçilen veteriner bu gün ve saat aralığında çalışmıyor.");

        var ayniGunRandevular = await _context.Randevular
            .Where(r => r.VeterinerId == istek.VeterinerId
                        && r.Tarih == istek.Tarih
                        && r.Durum != RandevuDurumu.Reddedildi)
            .ToListAsync();

        var cakisan = ayniGunRandevular.FirstOrDefault(r =>
            istek.BaslangicSaati < r.BitisSaati && r.BaslangicSaati < bitisSaati);

        if (cakisan != null)
        {
            return ServiceSonuc<RandevuDto>.Hata(
                $"Seçilen veterinerin {cakisan.BaslangicSaati:HH:mm} - {cakisan.BitisSaati:HH:mm} arasında başka bir randevusu bulunmaktadır.");
        }

        var randevu = new Randevular
        {
            PetId = istek.PetId,
            VeterinerId = istek.VeterinerId,
            ServiceId = istek.ServiceId,
            Tarih = istek.Tarih,
            BaslangicSaati = istek.BaslangicSaati,
            BitisSaati = bitisSaati,
            Ucret = servis.Ucret,
            Durum = RandevuDurumu.Bekliyor
        };

        _context.Randevular.Add(randevu);
        await _context.SaveChangesAsync();

        return ServiceSonuc<RandevuDto>.Tamam(new RandevuDto
        {
            Id = randevu.Id,
            PetAdi = pet.Ad,
            VeterinerAdSoyad = $"{veteriner.User?.Ad} {veteriner.User?.Soyad}".Trim(),
            HizmetAdi = servis.Ad,
            Tarih = randevu.Tarih,
            BaslangicSaati = randevu.BaslangicSaati.ToString("HH:mm"),
            BitisSaati = randevu.BitisSaati.ToString("HH:mm"),
            Ucret = randevu.Ucret,
            Durum = randevu.Durum.ToString()
        });
    }

    public async Task<ServiceSonuc<List<UygunHekimSaatleriDto>>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih)
    {
        var servis = await _context.Servisler.FirstOrDefaultAsync(s => s.Id == hizmetId);
        if (servis == null)
            return ServiceSonuc<List<UygunHekimSaatleriDto>>.Hata("Belirtilen hizmet bulunamadı.", bulunamadi: true);

        var yetkiliVetIdler = await _context.VeterinerServis
            .Where(vs => vs.ServiceId == hizmetId)
            .Select(vs => vs.VeterinerId)
            .ToListAsync();

        var veterinerler = await _context.Veterinerler
            .Include(v => v.User)
            .Where(v => yetkiliVetIdler.Contains(v.Id))
            .ToListAsync();

        var vardiyalar = await _context.Musaitlik
            .Where(m => yetkiliVetIdler.Contains(m.VeterinerId) && m.Gun == tarih.DayOfWeek)
            .OrderBy(m => m.BaslangicSaati)
            .ToListAsync();

        var randevular = await _context.Randevular
            .Where(r => yetkiliVetIdler.Contains(r.VeterinerId)
                        && r.Tarih == tarih
                        && r.Durum != RandevuDurumu.Reddedildi)
            .ToListAsync();

        var sonuc = new List<UygunHekimSaatleriDto>();

        foreach (var vet in veterinerler)
        {
            var vetVardiyalari = vardiyalar.Where(m => m.VeterinerId == vet.Id).ToList();
            if (!vetVardiyalari.Any()) continue;

            var vetRandevulari = randevular.Where(r => r.VeterinerId == vet.Id).ToList();
            var bosSaatler = new List<string>();

            foreach (var vardiya in vetVardiyalari)
            {
                var slot = vardiya.BaslangicSaati;
                while (true)
                {
                    var bitis = slot.AddMinutes(servis.SureDakika);
                    if (bitis <= slot || bitis > vardiya.BitisSaati)
                        break;

                    var gecmisMi = tarih.ToDateTime(slot) < DateTime.Now;
                    var cakismaVarMi = vetRandevulari.Any(r =>
                        slot < r.BitisSaati && r.BaslangicSaati < bitis);

                    if (!gecmisMi && !cakismaVarMi)
                        bosSaatler.Add(slot.ToString("HH:mm"));

                    slot = bitis;
                }
            }

            if (bosSaatler.Any())
            {
                sonuc.Add(new UygunHekimSaatleriDto
                {
                    VeterinerId = vet.Id,
                    VeterinerAdSoyad = $"{vet.User?.Ad} {vet.User?.Soyad}".Trim(),
                    HizmetAdi = servis.Ad,
                    SureDakika = servis.SureDakika,
                    Ucret = servis.Ucret,
                    UygunSaatler = bosSaatler.Distinct().ToList()
                });
            }
        }

        return ServiceSonuc<List<UygunHekimSaatleriDto>>.Tamam(sonuc);
    }

    public async Task<List<AsiTakvimiDto>> AsiTakvimiGetirAsync(string? hayvanAdi, string userId, bool yetkiliMi)
    {
        var sorgu = _context.AsiKayitlar
            .Include(a => a.Pet)
                .ThenInclude(p => p!.Owner)
            .AsQueryable();

        if (!yetkiliMi)
            sorgu = sorgu.Where(a => a.Pet!.OwnerId == userId);

        var kayitlar = await sorgu
            .OrderByDescending(a => a.YapildigiTarih)
            .ToListAsync();

        if (!string.IsNullOrWhiteSpace(hayvanAdi))
        {
            var aranan = hayvanAdi.Trim();
            kayitlar = kayitlar
                .Where(a => a.Pet != null && a.Pet.Ad.Contains(aranan, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        var bugun = DateOnly.FromDateTime(DateTime.Today);

        return kayitlar.Select(a => new AsiTakvimiDto
        {
            Id = a.Id,
            PetId = a.PetId,
            PetAdi = a.Pet?.Ad ?? "-",
            PetTuru = a.Pet?.Tur ?? "-",
            SahipAdSoyad = $"{a.Pet?.Owner?.Ad} {a.Pet?.Owner?.Soyad}".Trim(),
            AsiAdi = a.AsiAdi,
            YapildigiTarih = a.YapildigiTarih,
            SonrakiDozTarihi = a.SonrakiDozTarihi,
            Durum = !a.SonrakiDozTarihi.HasValue ? "Tek Doz"
                : a.SonrakiDozTarihi.Value < bugun ? "Gecikti"
                : a.SonrakiDozTarihi.Value <= bugun.AddDays(14) ? "Yaklaşıyor"
                : "Planlandı"
        }).ToList();
    }

    public async Task<List<HizmetCiroRaporDto>> HizmetCiroRaporuGetirAsync()
    {
        var veriler = await _context.Randevular
            .Include(r => r.Service)
            .Where(r => r.Durum != RandevuDurumu.Reddedildi)
            .Select(r => new
            {
                r.ServiceId,
                HizmetAdi = r.Service != null ? r.Service.Ad : "Bilinmeyen Hizmet",
                r.Durum,
                r.Ucret
            })
            .ToListAsync();

        return veriler
            .GroupBy(x => new { x.ServiceId, x.HizmetAdi })
            .Select(g => new HizmetCiroRaporDto
            {
                HizmetId = g.Key.ServiceId,
                HizmetAdi = g.Key.HizmetAdi,
                RandevuSayisi = g.Count(),
                TamamlananSayisi = g.Count(x => x.Durum == RandevuDurumu.Tamamlandi),
                ToplamCiro = Math.Round(g.Sum(x => (decimal)x.Ucret), 2)
            })
            .OrderByDescending(x => x.ToplamCiro)
            .ToList();
    }

    public async Task<List<VeterinerDto>> VeterinerleriGetirAsync(string? uzmanlik = null)
    {
    var veterinerler = await _context.Veterinerler
        .Include(v => v.User)
        .ToListAsync();

    if (!string.IsNullOrWhiteSpace(uzmanlik))
    {
        var aranan = uzmanlik.Trim();
        veterinerler = veterinerler
            .Where(v => v.UzmanlikAlani.Contains(aranan, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    var vetHizmetleri = await _context.VeterinerServis
        .Join(
            _context.Servisler,
            vs => vs.ServiceId,
            s => s.Id,
            (vs, s) => new { vs.VeterinerId, HizmetAdi = s.Ad })
        .ToListAsync();

    return veterinerler.Select(v => new VeterinerDto
    {
        Id = v.Id,
        AdSoyad = $"{v.User?.Ad} {v.User?.Soyad}".Trim(),
        Email = v.User?.Email ?? string.Empty,
        UzmanlikAlani = v.UzmanlikAlani,
        Biyografi = v.Biyografi,
        Hizmetler = vetHizmetleri
            .Where(h => h.VeterinerId == v.Id)
            .Select(h => h.HizmetAdi)
            .ToList()
    }).ToList();
    }
}