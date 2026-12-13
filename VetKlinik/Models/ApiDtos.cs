namespace VetKlinik.Models;

public record AsiKaydiDto(string AsiAdi, DateOnly Tarih);

public record AsiTakvimiDto(
    int EvcilHayvanId,
    string EvcilHayvanAdi,
    List<AsiKaydiDto> GecmisAsilar,
    List<AsiKaydiDto> YaklasanAsilar);
