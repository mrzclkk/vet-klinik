namespace VetKlinik.Models;

public record AnaSayfaViewModel(List<Hizmet> Hizmetler, List<CalismaSaati> CalismaSaatleri);

public record AdminOzetiViewModel(
    int BekleyenRandevu,
    int BugunkuRandevu,
    int HizmetSayisi,
    int VeterinerSayisi,
    int UyeSayisi);

// Yönetim panelindeki kullanıcı listesinin bir satırı
public record KullaniciSatiri(
    string Id,
    string AdSoyad,
    string Eposta,
    string Rol,
    int? VeterinerId,
    int HayvanSayisi,
    int RandevuSayisi,
    int AsiSayisi)
{
    // Silinebiliyorsa null
    public string? SilinememeNedeni =>
        Rol == Roller.Admin ? "Yönetici hesapları silinemez."
        : VeterinerId is not null ? "Veteriner hesabı, Veterinerler sayfasından hekimle birlikte silinir."
        : RandevuSayisi > 0 || AsiSayisi > 0 ? "Evcil hayvanlarının randevu veya aşı kaydı olan üye silinemez."
        : null;
}

public class ErrorViewModel
{
    public string? RequestId { get; set; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
