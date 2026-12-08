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
