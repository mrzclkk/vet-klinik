namespace VetKlinik.Models;

public class Hizmet
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }

    public List<Veteriner> Veterinerler { get; set; } = [];
    public List<Randevu> Randevular { get; set; } = [];
}
