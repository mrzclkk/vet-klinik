namespace VetKlinik.Models;

public class UzmanlikAlani
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";

    public List<Veteriner> Veterinerler { get; set; } = [];
}
