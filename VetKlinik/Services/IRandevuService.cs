namespace VetKlinik.Services;

// Sayfalar, API ve MCP randevu işlemleri için hep bu servisi kullanır
public interface IRandevuService
{
    Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih);
    Task<RandevuSonuc> OlusturAsync(int evcilHayvanId, int veterinerId, int hizmetId, DateTime baslangic, string kullaniciId);
    Task<RandevuSonuc> GuncelleAsync(int randevuId, int veterinerId, DateTime baslangic, string kullaniciId);
}

public record UygunSaatDto(int VeterinerId, string VeterinerAdi, DateTime Baslangic);

public record RandevuSonuc(bool Basarili, string? Hata, int? RandevuId);
