using eVet.DTOs;

namespace eVet.Services;

public interface IKlinikService
{
    Task<List<VeterinerDto>> VeterinerleriGetirAsync(string? uzmanlik = null);
    Task<ServiceSonuc<RandevuDto>> RandevuOlusturAsync(RandevuOlusturIstekDto istek, string userId, bool adminMi);
    Task<ServiceSonuc<List<UygunHekimSaatleriDto>>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih);
    Task<List<AsiTakvimiDto>> AsiTakvimiGetirAsync(string? hayvanAdi, string userId, bool yetkiliMi);
    Task<List<HizmetCiroRaporDto>> HizmetCiroRaporuGetirAsync();
}