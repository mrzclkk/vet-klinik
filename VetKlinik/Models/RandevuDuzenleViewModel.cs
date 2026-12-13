using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class RandevuDuzenleViewModel
{
    public int Id { get; set; }
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = "";
    public string HayvanAdi { get; set; } = "";
    public int MevcutVeterinerId { get; set; }
    public string MevcutVeterinerAdi { get; set; } = "";
    public DateTime MevcutBaslangic { get; set; }

    [Display(Name = "Veteriner")]
    [Required(ErrorMessage = "Veteriner seçin.")]
    public int? VeterinerId { get; set; }

    [Display(Name = "Başlangıç saati")]
    [Required(ErrorMessage = "Uygun bir saat seçin.")]
    public DateTime? Baslangic { get; set; }
}
