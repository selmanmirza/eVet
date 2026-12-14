namespace eVet.DTOs;

public class ServiceSonuc<T>
{
    public bool Basarili { get; set; }
    public string? HataMesaji { get; set; }
    public string? HataAlani { get; set; }
    public bool Bulunamadi { get; set; }
    public T? Veri { get; set; }

    public static ServiceSonuc<T> Tamam(T veri) =>
        new() { Basarili = true, Veri = veri };

    public static ServiceSonuc<T> Hata(string mesaj, string? alan = null, bool bulunamadi = false) =>
        new() { Basarili = false, HataMesaji = mesaj, HataAlani = alan, Bulunamadi = bulunamadi };
}

public class RandevuOlusturIstekDto
{
    public int PetId { get; set; }
    public int VeterinerId { get; set; }
    public int ServiceId { get; set; }
    public DateOnly Tarih { get; set; }
    public TimeOnly BaslangicSaati { get; set; }
}

public class RandevuDto
{
    public int Id { get; set; }
    public string PetAdi { get; set; } = string.Empty;
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public string HizmetAdi { get; set; } = string.Empty;
    public DateOnly Tarih { get; set; }
    public string BaslangicSaati { get; set; } = string.Empty;
    public string BitisSaati { get; set; } = string.Empty;
    public float Ucret { get; set; }
    public string Durum { get; set; } = string.Empty;
}

public class UygunHekimSaatleriDto
{
    public int VeterinerId { get; set; }
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public string HizmetAdi { get; set; } = string.Empty;
    public int SureDakika { get; set; }
    public float Ucret { get; set; }
    public List<string> UygunSaatler { get; set; } = new();
}

public class AsiTakvimiDto
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetAdi { get; set; } = string.Empty;
    public string PetTuru { get; set; } = string.Empty;
    public string SahipAdSoyad { get; set; } = string.Empty;
    public string AsiAdi { get; set; } = string.Empty;
    public DateOnly YapildigiTarih { get; set; }
    public DateOnly? SonrakiDozTarihi { get; set; }
    public string Durum { get; set; } = string.Empty;
}

public class HizmetCiroRaporDto
{
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public int RandevuSayisi { get; set; }
    public int TamamlananSayisi { get; set; }
    public decimal ToplamCiro { get; set; }
}

public class VeterinerDto
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string UzmanlikAlani { get; set; } = string.Empty;
    public string? Biyografi { get; set; }
    public List<string> Hizmetler { get; set; } = new();
}