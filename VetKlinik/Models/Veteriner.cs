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
}

public class UzmanlikAlani
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";

    public List<Veteriner> Veterinerler { get; set; } = [];
}
