using System.ComponentModel.DataAnnotations;

namespace eVet.ViewModels;

public class RandevuCreateViewModel
{
    [Required(ErrorMessage="Evcil hayvan girilmesi zorunludur.")]
    public int PetId {get; set;}

    [Required(ErrorMessage="Veteriner seçmek zorunludur.")]
    public int VeterinerId {get; set;}

    [Required(ErrorMessage="Hizmet seçmek zorunludur.")]
    public int ServiceId {get; set;}

    [Required(ErrorMessage="Tarih seçmek zorunludur.")]
    public DateOnly Tarih {get; set;} = DateOnly.FromDateTime(DateTime.Today);

    [Required(ErrorMessage="Başlangıç saati seçmek zorunludur.")]
    public TimeOnly BaslangicSaati {get; set;}
    
}