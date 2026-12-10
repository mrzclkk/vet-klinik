using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Models;

public class ApplicationUser : IdentityUser
{
    public string AdSoyad { get; set; } = "";

    public List<EvcilHayvan> EvcilHayvanlar { get; set; } = [];
}
