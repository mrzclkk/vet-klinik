using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetKlinik.Models;

public class RandevuOlusturViewModel
{
    public List<SelectListItem> Hayvanlar { get; set; } = [];
    public List<SelectListItem> Hizmetler { get; set; } = [];
}
