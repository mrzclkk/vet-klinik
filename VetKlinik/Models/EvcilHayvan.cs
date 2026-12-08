namespace VetKlinik.Models;

public class EvcilHayvan
{
    public int Id { get; set; }

    public string SahipId { get; set; } = "";
    public ApplicationUser? Sahip { get; set; }

    public string Ad { get; set; } = "";
    public string Tur { get; set; } = "";
    public string Irk { get; set; } = "";
    public DateOnly DogumTarihi { get; set; }
    public decimal Kilo { get; set; }
    public string? FotografYolu { get; set; }

    public List<AsiKaydi> AsiKayitlari { get; set; } = [];
    public List<Randevu> Randevular { get; set; } = [];
}
