using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Yeni veteriner formu: ortak alanlara ek olarak hekimin giriş hesabı bilgileri istenir
public class VeterinerOlusturViewModel : VeterinerFormViewModel
{
    [Display(Name = "E-posta")]
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(100, ErrorMessage = "E-posta en fazla 100 karakter olabilir.")]
    public string Eposta { get; set; } = "";

    [Display(Name = "Parola")]
    [Required(ErrorMessage = "Parola zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Parola en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    public string Parola { get; set; } = "";
}
