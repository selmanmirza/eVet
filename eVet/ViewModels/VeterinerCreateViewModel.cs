using System.ComponentModel.DataAnnotations;

namespace eVet.ViewModels;

public class VeterinerCreateViewModel
{
    [Required(ErrorMessage="Ad girmek zorunludur.")]
    [StringLength(50)]
    public string Ad {get; set;} = string.Empty; 

    [Required(ErrorMessage="Soyad girmek zorunludur.")]
    [StringLength(50)]
    public string Soyad {get; set;}

    [Required(ErrorMessage="E-posta girmek zorunludur.")]
    [EmailAddress(ErrorMessage="Geçerli bir E-posta adresi giriniz.")]
    public string Email {get; set;} = string.Empty;

    [Required(ErrorMessage="Şifre girmek zorunludur.")]
    [DataType(DataType.Password)]
    [MinLength(6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
    public string Password {get; set;} = string.Empty;

    [Required(ErrorMessage="Uzmanlık alanı doldurulmak zorundadır.")]
    [StringLength(150)]
    public string UzmanlikAlani {get; set;} = string.Empty;

    [StringLength(500)]
    public string? Biyografi {get; set;}

    public List<int> SeciliServisIdleri { get; set; } = new List<int>();

}
