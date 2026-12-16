using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class RandevuOlusturViewModel
{
    public List<SelectListItem> Hayvanlar { get; set; } = [];
    public List<SelectListItem> Hizmetler { get; set; } = [];

    // Hizmet veya hayvan sayfasından gelindiğinde form bu seçimlerle açılır
    public int? SeciliHizmetId { get; set; }
    public int? SeciliHayvanId { get; set; }
}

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

public class MuayeneNotuFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Muayene notu")]
    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    public string MuayeneNotu { get; set; } = "";
}
