using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Hizmet
{
    public int Id { get; set; }

    [Display(Name = "Hizmet adı")]
    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Hizmet adı en fazla 100 karakter olabilir.")]
    public string Ad { get; set; } = "";

    [Display(Name = "Süre (dakika)")]
    [Required(ErrorMessage = "Süre zorunludur.")]
    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    public int SureDakika { get; set; }

    [Display(Name = "Ücret (TL)")]
    [Required(ErrorMessage = "Ücret zorunludur.")]
    [Range(typeof(decimal), "0", "1000000", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Ücret 0 ile 1.000.000 arasında olmalıdır.")]
    public decimal Ucret { get; set; }

    public List<Veteriner> Veterinerler { get; set; } = [];
    public List<Randevu> Randevular { get; set; } = [];
}
