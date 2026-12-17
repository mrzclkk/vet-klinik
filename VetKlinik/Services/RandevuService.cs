using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public class RandevuService(ApplicationDbContext db) : IRandevuService
{
    // Randevular hekimin müsaitlik başlangıcından itibaren 15 dakikalık adımlarla verilir
    private static readonly TimeSpan Adim = TimeSpan.FromMinutes(15);

    public async Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih)
    {
        var hizmet = await db.Hizmetler.FindAsync(hizmetId);
        if (hizmet is null)
            return [];

        var veterinerler = await db.Veterinerler
            .AsNoTracking()
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        var gunler = await GunBilgileriGetirAsync(veterinerler.Select(v => v.Id).ToList(), tarih);

        var sonuc = new List<UygunSaatDto>();
        foreach (var veteriner in veterinerler)
        {
            var gun = gunler[veteriner.Id];
            foreach (var musaitlik in gun.Musaitlikler.OrderBy(m => m.Baslangic))
            {
                for (var saat = musaitlik.Baslangic.ToTimeSpan(); saat < musaitlik.Bitis.ToTimeSpan(); saat += Adim)
                {
                    var baslangic = tarih.ToDateTime(TimeOnly.FromTimeSpan(saat));
                    // Randevu alırken kullanılan kuralların aynısı
                    if (ZamanHatasi(baslangic, hizmet.SureDakika, gun) is null)
                        sonuc.Add(new UygunSaatDto(veteriner.Id, veteriner.AdSoyad, baslangic));
                }
            }
        }

        return sonuc.OrderBy(s => s.Baslangic).ThenBy(s => s.VeterinerAdi).ToList();
    }

    public async Task<RandevuSonuc> OlusturAsync(
        int evcilHayvanId, int veterinerId, int hizmetId, DateTime baslangic, string kullaniciId)
    {
        // Çakışma kontrolü ile kayıt arasına başka bir randevu girmesin
        await using var islem = await db.Database.BeginTransactionAsync();

        // Evcil hayvan, randevuyu alan kullanıcıya ait olmalı
        if (!await db.EvcilHayvanlar.AnyAsync(h => h.Id == evcilHayvanId && h.SahipId == kullaniciId))
            return Hatali("Evcil hayvan bulunamadı.");

        var hizmet = await db.Hizmetler.FindAsync(hizmetId);
        if (hizmet is null)
            return Hatali("Hizmet bulunamadı.");

        var hata = await KurallariKontrolEtAsync(veterinerId, hizmetId, baslangic, hizmet.SureDakika);
        if (hata is not null)
            return Hatali(hata);

        var randevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            Baslangic = baslangic,
            // Süre ve ücret kopyalanır; hizmet sonradan değişse de randevu değişmez
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor
        };
        db.Randevular.Add(randevu);
        await db.SaveChangesAsync();
        await islem.CommitAsync();
        return new RandevuSonuc(true, null, randevu.Id);
    }

    public async Task<RandevuSonuc> GuncelleAsync(
        int randevuId, int veterinerId, DateTime baslangic, string kullaniciId)
    {
        await using var islem = await db.Database.BeginTransactionAsync();

        var randevu = await db.Randevular
            .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan!.SahipId == kullaniciId);
        if (randevu is null)
            return Hatali("Randevu bulunamadı.");

        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return Hatali("Yalnızca onay bekleyen randevu değiştirilebilir.");

        var hata = await KurallariKontrolEtAsync(
            veterinerId, randevu.HizmetId, baslangic, randevu.SureDakika, randevu.Id);
        if (hata is not null)
            return Hatali(hata);

        randevu.VeterinerId = veterinerId;
        randevu.Baslangic = baslangic;
        await db.SaveChangesAsync();
        await islem.CommitAsync();
        return new RandevuSonuc(true, null, randevu.Id);
    }

    private async Task<string?> KurallariKontrolEtAsync(
        int veterinerId, int hizmetId, DateTime baslangic, int sureDakika, int? haricRandevuId = null)
    {
        // Hekim o hizmeti veriyor olmalı
        if (!await db.Veterinerler.AnyAsync(v => v.Id == veterinerId && v.Hizmetler.Any(h => h.Id == hizmetId)))
            return "Seçilen veteriner bu hizmeti vermiyor.";

        var gunler = await GunBilgileriGetirAsync([veterinerId], DateOnly.FromDateTime(baslangic), haricRandevuId);
        return ZamanHatasi(baslangic, sureDakika, gunler[veterinerId]);
    }

    // Hekimlerin belirli bir gündeki durumu; kaç hekim olursa olsun üç sorgu yapılır
    private async Task<Dictionary<int, GunBilgisi>> GunBilgileriGetirAsync(
        List<int> veterinerIdleri, DateOnly tarih, int? haricRandevuId = null)
    {
        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);

        var klinik = await db.CalismaSaatleri
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Gun == tarih.DayOfWeek);

        var musaitlikler = await db.Musaitlikler
            .AsNoTracking()
            .Where(m => veterinerIdleri.Contains(m.VeterinerId) && m.Gun == tarih.DayOfWeek)
            .ToListAsync();

        // Reddedilen ve iptal edilen randevular saati meşgul etmez
        var randevular = await db.Randevular
            .AsNoTracking()
            .Where(r => veterinerIdleri.Contains(r.VeterinerId)
                && r.Baslangic >= gunBasi && r.Baslangic < gunSonu
                && r.Id != haricRandevuId
                && r.Durum != RandevuDurumu.Reddedildi
                && r.Durum != RandevuDurumu.Iptal)
            .ToListAsync();

        return veterinerIdleri.ToDictionary(id => id, id => new GunBilgisi(
            klinik,
            musaitlikler.Where(m => m.VeterinerId == id).ToList(),
            randevular.Where(r => r.VeterinerId == id).ToList()));
    }

    // Zamanla ilgili kurallar; sorun yoksa null döner
    private static string? ZamanHatasi(DateTime baslangic, int sureDakika, GunBilgisi gun)
    {
        if (baslangic <= DateTime.Now)
            return "Geçmiş bir zamana randevu alınamaz.";

        var basla = baslangic.TimeOfDay;
        var bitir = basla + TimeSpan.FromMinutes(sureDakika);

        if (gun.Klinik is null)
            return "Klinik bu gün kapalı.";

        if (basla < gun.Klinik.Acilis.ToTimeSpan() || bitir > gun.Klinik.Kapanis.ToTimeSpan())
            return $"Randevu klinik çalışma saatleri ({gun.Klinik.Acilis:HH:mm}–{gun.Klinik.Kapanis:HH:mm}) dışında kalıyor.";

        var musaitlikler = gun.Musaitlikler
            .Where(m => basla >= m.Baslangic.ToTimeSpan() && bitir <= m.Bitis.ToTimeSpan())
            .ToList();
        if (musaitlikler.Count == 0)
            return "Veteriner bu saatlerde müsait değil.";

        // 13:07 gibi ara saatler kabul edilmez
        if (!musaitlikler.Any(m => (basla - m.Baslangic.ToTimeSpan()).Ticks % Adim.Ticks == 0))
            return "Randevular 15 dakikada bir başlar. Uygun saatlerden birini seçin.";

        var yeniBitis = baslangic.AddMinutes(sureDakika);
        if (gun.Randevular.Any(r => baslangic < r.Baslangic.AddMinutes(r.SureDakika) && r.Baslangic < yeniBitis))
            return "Veterinerin bu saatte başka bir randevusu var.";

        return null;
    }

    private static RandevuSonuc Hatali(string hata) => new(false, hata, null);

    private record GunBilgisi(CalismaSaati? Klinik, List<Musaitlik> Musaitlikler, List<Randevu> Randevular);
}
