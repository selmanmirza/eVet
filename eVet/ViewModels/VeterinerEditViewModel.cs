using System.ComponentModel.DataAnnotations;

namespace eVet.ViewModels;

public class VeterinerEditViewModel
{
    public int Id {get; set;}

    [Required(ErrorMessage="Ad girmek zorunludur.")]
    [StringLength(50)]
    public string Ad {get; set;} = string.Empty; 

    [Required(ErrorMessage="Soyad girmek zorunludur.")]
    [StringLength(50)]
    public string Soyad {get; set;}

    [Required(ErrorMessage="Uzmanlık alanı doldurulmak zorundadır.")]
    [StringLength(150)]
    public string UzmanlikAlani {get; set;} = string.Empty;

    [StringLength(500)]
    public string? Biyografi {get; set;}

    public List<int> SeciliServisIdleri { get; set; } = new List<int>();
}