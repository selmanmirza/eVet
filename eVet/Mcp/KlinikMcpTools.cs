using System.ComponentModel;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using eVet.DTOs;
using eVet.Services;
using ModelContextProtocol.Server;

namespace eVet.Mcp;

[McpServerToolType]
public class KlinikMcpTools
{
    private static readonly JsonSerializerOptions JsonAyar = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly IKlinikService _klinikService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public KlinikMcpTools(IKlinikService klinikService, IHttpContextAccessor httpContextAccessor)
    {
        _klinikService = klinikService;
        _httpContextAccessor = httpContextAccessor;
    }

    private (string? userId, bool adminMi, bool yetkiliMi) KullaniciBilgisiniAl()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier);
        var adminMi = user?.IsInRole("Admin") == true;
        var yetkiliMi = adminMi || user?.IsInRole("Veteriner") == true;
        return (userId, adminMi, yetkiliMi);
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirli bir hizmet ve tarih için boş olan veteriner hekimleri ve uygun randevu saatlerini listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmetin veritabanı ID değeri (örn: 1)")] int hizmetId,
        [Description("Tarih (YYYY-AA-GG formatında, örn: 2026-12-21)")] string tarih)
    {
        if (!DateOnly.TryParse(tarih, out var hedefTarih))
            return JsonSerializer.Serialize(new { basarili = false, mesaj = "Geçersiz tarih formatı. Örnek: 2026-12-21" }, JsonAyar);

        var sonuc = await _klinikService.UygunSaatleriGetirAsync(hizmetId, hedefTarih);
        if (!sonuc.Basarili)
            return JsonSerializer.Serialize(new { basarili = false, mesaj = sonuc.HataMesaji }, JsonAyar);

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            tarih = hedefTarih.ToString("yyyy-MM-dd"),
            uygunHekimler = sonuc.Veri
        }, JsonAyar);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Giriş yapan kullanıcının yetkisi dahilindeki evcil hayvanın geçmiş ve yaklaşan aşı kayıtlarını döndürür.")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanın adı (boş bırakılırsa yetkili olunan tüm hayvanların aşıları döner)")] string? hayvanAdi = null)
    {
        var (userId, _, yetkiliMi) = KullaniciBilgisiniAl();
        if (string.IsNullOrEmpty(userId))
            return JsonSerializer.Serialize(new { basarili = false, mesaj = "Yetkisiz erişim." }, JsonAyar);

        var asilar = await _klinikService.AsiTakvimiGetirAsync(hayvanAdi, userId, yetkiliMi);
        return JsonSerializer.Serialize(new
        {
            basarili = true,
            kayitSayisi = asilar.Count,
            asilar
        }, JsonAyar);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Bekliyor durumunda yeni bir veteriner randevusu oluşturur. Müsaitlik veya çakışma sorunu varsa nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvanın ID değeri")] int petId,
        [Description("Veteriner hekimin ID değeri")] int veterinerId,
        [Description("Hizmetin ID değeri")] int serviceId,
        [Description("Randevu tarihi (YYYY-AA-GG formatında, örn: 2026-12-21)")] string tarih,
        [Description("Başlangıç saati (SS:DD formatında, örn: 10:00)")] string baslangicSaati)
    {
        var (userId, adminMi, _) = KullaniciBilgisiniAl();
        if (string.IsNullOrEmpty(userId))
            return JsonSerializer.Serialize(new { basarili = false, mesaj = "Yetkisiz erişim." }, JsonAyar);

        if (!DateOnly.TryParse(tarih, out var randevuTarihi))
            return JsonSerializer.Serialize(new { basarili = false, mesaj = "Geçersiz tarih formatı. Örnek: 2026-12-21" }, JsonAyar);

        if (!TimeOnly.TryParse(baslangicSaati, out var saat))
            return JsonSerializer.Serialize(new { basarili = false, mesaj = "Geçersiz saat formatı. Örnek: 10:00" }, JsonAyar);

        var istek = new RandevuOlusturIstekDto
        {
            PetId = petId,
            VeterinerId = veterinerId,
            ServiceId = serviceId,
            Tarih = randevuTarihi,
            BaslangicSaati = saat
        };

        var sonuc = await _klinikService.RandevuOlusturAsync(istek, userId, adminMi);
        if (!sonuc.Basarili)
            return JsonSerializer.Serialize(new { basarili = false, mesaj = sonuc.HataMesaji }, JsonAyar);

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            mesaj = "Randevu 'Bekliyor' durumunda oluşturuldu.",
            randevu = sonuc.Veri
        }, JsonAyar);
    }
}