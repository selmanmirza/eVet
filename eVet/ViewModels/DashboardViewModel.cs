using eVet.Models;

namespace eVet.ViewModels;

public class DashboardViewModel
{
    public bool GirisYapildiMi { get; set; }
    public string KullaniciAdSoyad { get; set; } = string.Empty;
    public string Rol { get; set; } = "Kisi";

    public int BugunkuRandevuSayisi { get; set; }
    public int BekleyenRandevuSayisi { get; set; }
    public int OnaylananRandevuSayisi { get; set; }
    public int TamamlananRandevuSayisi { get; set; }

    public int ToplamPetSayisi { get; set; }
    public int KediSayisi { get; set; }
    public int KopekSayisi { get; set; }
    public int DigerPetSayisi { get; set; }

    public int YaklasanAsiSayisi { get; set; }
    public int GecikenAsiSayisi { get; set; }

    public int AktifVardiyaSayisi { get; set; }
    public int VeterinerSayisi { get; set; }
    public int HizmetSayisi { get; set; }

    public List<Randevular> Randevular { get; set; } = new();
    public List<AsiKayitlari> YaklasanAsilar { get; set; } = new();
    public List<Service> Hizmetler { get; set; } = new();
}