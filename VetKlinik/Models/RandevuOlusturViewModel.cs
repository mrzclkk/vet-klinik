using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetKlinik.Models;

public class RandevuOlusturViewModel
{
    public List<SelectListItem> Hayvanlar { get; set; } = [];
    public List<SelectListItem> Hizmetler { get; set; } = [];

    // Hizmet veya hayvan sayfasından gelindiğinde form bu seçimlerle açılır
    public int? SeciliHizmetId { get; set; }
    public int? SeciliHayvanId { get; set; }
}
