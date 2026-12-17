namespace VetKlinik.Models;

public record AsiKaydiDto(string AsiAdi, DateOnly Tarih);

public record AsiTakvimiDto(
    int EvcilHayvanId,
    string EvcilHayvanAdi,
    List<AsiKaydiDto> GecmisAsilar,
    List<AsiKaydiDto> GecikenAsilar,
    List<AsiKaydiDto> YaklasanAsilar)
{
    // API ve MCP aracı aynı takvimi buradan üretir
    public static AsiTakvimiDto Olustur(int hayvanId, string hayvanAdi, List<AsiKaydi> kayitlar)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var yapilan = kayitlar
            .Where(a => a.YapildigiTarih <= bugun)
            .OrderByDescending(a => a.YapildigiTarih)
            .ThenBy(a => a.AsiAdi)
            .Select(a => new AsiKaydiDto(a.AsiAdi, a.YapildigiTarih))
            .ToList();
        var bekleyen = AsiKaydi.BekleyenDozlar(kayitlar)
            .Select(a => new AsiKaydiDto(a.AsiAdi, a.SonrakiDozTarihi!.Value))
            .ToList();

        return new AsiTakvimiDto(hayvanId, hayvanAdi, yapilan,
            bekleyen.Where(a => a.Tarih < bugun).ToList(),
            bekleyen.Where(a => a.Tarih >= bugun).ToList());
    }
}
