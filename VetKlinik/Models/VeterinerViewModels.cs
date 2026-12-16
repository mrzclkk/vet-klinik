using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class VeterinerFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Ad soyad")]
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    public string AdSoyad { get; set; } = "";

    [Display(Name = "Uzmanlık alanları")]
    [MinLength(1, ErrorMessage = "En az bir uzmanlık alanı seçin.")]
    public List<int> UzmanlikIdleri { get; set; } = [];

    [Display(Name = "Verebildiği hizmetler")]
    [MinLength(1, ErrorMessage = "En az bir hizmet seçin.")]
    public List<int> HizmetIdleri { get; set; } = [];

    // Formdaki seçenekler (formdan geri gelmez, her seferinde veritabanından doldurulur)
    public List<UzmanlikAlani> TumUzmanliklar { get; set; } = [];
    public List<Hizmet> TumHizmetler { get; set; } = [];
}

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
