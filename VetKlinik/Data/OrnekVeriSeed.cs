using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

// Uygulama ilk açıldığında sayfalar, raporlar ve asistanlar denenebilsin diye örnek hayvan, aşı ve randevu ekler.
// Yalnızca veritabanında hiç evcil hayvan yoksa çalışır; gerçek kayıtların arasına karışmaz.
public static class OrnekVeriSeed
{
    public static async Task EkleAsync(ApplicationDbContext db, List<string> sahipIdleri, string veterinerKullaniciId)
    {
        if (await db.EvcilHayvanlar.AnyAsync())
            return;

        // İlk üyenin iki hayvanı, diğerlerinin birer hayvanı olur
        var pamuk = Hayvan(sahipIdleri[0], "Pamuk", "Kedi", "Van Kedisi", new DateOnly(2022, 4, 12), 4.2m);
        var karabas = Hayvan(sahipIdleri[0], "Karabaş", "Köpek", "Kangal", new DateOnly(2020, 9, 3), 38.5m);
        var boncuk = Hayvan(sahipIdleri[1], "Boncuk", "Köpek", "Golden Retriever", new DateOnly(2023, 6, 21), 24m);
        var limon = Hayvan(sahipIdleri[2], "Limon", "Tavşan", "Hollanda Lop", new DateOnly(2024, 2, 15), 1.8m);

        // Tarihler ilk açılış gününe göre hesaplanır; "bugün" ve "bu hafta" soruları boş kalmaz
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        DozuGelecek(boncuk, "Kuduz", bugun);
        DozuGelecek(limon, "Miksomatoz", bugun.AddDays(1));
        DozuGelecek(pamuk, "Karma", bugun.AddDays(3));
        DozuGelecek(karabas, "Bronşit", bugun.AddDays(6));
        DozuGelecek(karabas, "Karma", bugun.AddDays(-26)); // gecikmiş
        Yapildi(pamuk, "Kuduz", IsGunu(bugun, -1));
        Yapildi(karabas, "Kuduz", IsGunu(bugun, -2));

        db.EvcilHayvanlar.AddRange(pamuk, karabas, boncuk, limon);

        var veteriner = await db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstAsync(v => v.KullaniciId == veterinerKullaniciId);

        // (kaçıncı iş günü, saat, hizmet, hayvan, durum, muayene notu); 0 = bugün, hafta sonuysa pazartesi
        (int Gun, int Saat, string Hizmet, EvcilHayvan Hayvan, RandevuDurumu Durum, string? Not)[] randevular =
        [
            (-3, 10, "Muayene", pamuk, RandevuDurumu.Tamamlandi, "Genel kontrol yapıldı, sağlıklı."),
            (-2, 10, "Muayene", limon, RandevuDurumu.Tamamlandi, "Kilo takibi yapıldı, beslenme önerisi verildi."),
            (-2, 11, "Aşı", karabas, RandevuDurumu.Tamamlandi, "Kuduz aşısı yapıldı."),
            (-1, 14, "Aşı", pamuk, RandevuDurumu.Tamamlandi, "Kuduz aşısı yapıldı."),
            (-1, 15, "Diş temizliği", boncuk, RandevuDurumu.Iptal, null),
            (0, 10, "Muayene", karabas, RandevuDurumu.Onaylandi, null),
            (0, 14, "Aşı", boncuk, RandevuDurumu.Onaylandi, null),
            (0, 16, "Muayene", limon, RandevuDurumu.Onaylandi, null),
            (1, 9, "Diş temizliği", pamuk, RandevuDurumu.Onaylandi, null),
            (1, 11, "Aşı", limon, RandevuDurumu.Bekliyor, null),
            (2, 10, "Kısırlaştırma", boncuk, RandevuDurumu.Bekliyor, null),
            (4, 14, "Aşı", karabas, RandevuDurumu.Onaylandi, null),
            (5, 10, "Muayene", pamuk, RandevuDurumu.Bekliyor, null),
            (6, 16, "Muayene", karabas, RandevuDurumu.Reddedildi, null)
        ];

        foreach (var r in randevular)
        {
            var gun = IsGunu(bugun, r.Gun);
            var saat = new TimeOnly(r.Saat, 0);

            // Admin hekimin hizmetini veya müsaitliğini değiştirdiyse kurala uymayan örnek atlanır
            var hizmet = veteriner.Hizmetler.FirstOrDefault(h => h.Ad == r.Hizmet);
            if (hizmet is null || !veteriner.Musaitlikler.Any(m => m.Gun == gun.DayOfWeek
                    && m.Baslangic <= saat && saat.ToTimeSpan() + TimeSpan.FromMinutes(hizmet.SureDakika) <= m.Bitis.ToTimeSpan()))
                continue;

            db.Randevular.Add(new Randevu
            {
                EvcilHayvan = r.Hayvan,
                Veteriner = veteriner,
                Hizmet = hizmet,
                Baslangic = gun.ToDateTime(saat),
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = r.Durum,
                MuayeneNotu = r.Not
            });
        }

        await db.SaveChangesAsync();

        static EvcilHayvan Hayvan(string sahipId, string ad, string tur, string irk, DateOnly dogum, decimal kilo) =>
            new() { SahipId = sahipId, Ad = ad, Tur = tur, Irk = irk, DogumTarihi = dogum, Kilo = kilo };
    }

    // Aşılar yılda bir yinelenir: bir yıl önce yapılmış, sonraki dozu verilen güne gelen kayıt
    private static void DozuGelecek(EvcilHayvan hayvan, string asi, DateOnly dozTarihi) =>
        hayvan.AsiKayitlari.Add(new AsiKaydi { AsiAdi = asi, YapildigiTarih = dozTarihi.AddYears(-1), SonrakiDozTarihi = dozTarihi });

    private static void Yapildi(EvcilHayvan hayvan, string asi, DateOnly tarih) =>
        hayvan.AsiKayitlari.Add(new AsiKaydi { AsiAdi = asi, YapildigiTarih = tarih, SonrakiDozTarihi = tarih.AddYears(1) });

    // Hafta sonlarını atlayarak bugünden n iş günü ileri (veya eksi ise geri) gider
    private static DateOnly IsGunu(DateOnly bugun, int n)
    {
        var gun = bugun;
        if (n >= 0)
            while (HaftaSonu(gun))
                gun = gun.AddDays(1);

        for (var kalan = Math.Abs(n); kalan > 0;)
        {
            gun = gun.AddDays(Math.Sign(n));
            if (!HaftaSonu(gun))
                kalan--;
        }
        return gun;
    }

    private static bool HaftaSonu(DateOnly gun) =>
        gun.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
}
