namespace VetKlinik.Models;

public record AnaSayfaViewModel(List<Hizmet> Hizmetler, List<CalismaSaati> CalismaSaatleri);

public record AdminOzetiViewModel(
    int BekleyenRandevu,
    int BugunkuRandevu,
    int HizmetSayisi,
    int VeterinerSayisi,
    int UyeSayisi);

public class ErrorViewModel
{
    public string? RequestId { get; set; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
