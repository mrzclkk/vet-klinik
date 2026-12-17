using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Veteriner
{
    public int Id { get; set; }

    [StringLength(100)]
    public string AdSoyad { get; set; } = "";

    // Hekimin giriş hesabı
    public string? KullaniciId { get; set; }
    public ApplicationUser? Kullanici { get; set; }

    public List<UzmanlikAlani> Uzmanliklar { get; set; } = [];
    public List<Hizmet> Hizmetler { get; set; } = [];
    public List<Musaitlik> Musaitlikler { get; set; } = [];
    public List<Randevu> Randevular { get; set; } = [];

    // "Dr. Ayşe Demir" -> "AD"
    public string BasHarfler() => string.Concat(AdSoyad.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Where(k => !k.EndsWith('.')).Take(2).Select(k => k[0]));
}

public class UzmanlikAlani
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";

    public List<Veteriner> Veterinerler { get; set; } = [];
}
