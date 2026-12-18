using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

// Uygulama açılışında temel rolleri ve ödevde istenen admin hesaplarını oluşturur
public static class IdentitySeed
{
    private static readonly (string Eposta, string AdSoyad)[] AdminHesaplari =
    [
        ("b241200060@sakarya.edu.tr", "Melik Mirza Çelik"),
        ("b241200004@sakarya.edu.tr", "Agah Faruk Küçük")
    ];

    // Veteriner ve üye rollerini elle denemek için örnek hesaplar (parola: sau)
    private const string VeterinerEposta = "ayse.demir@ornek.com";
    private const string VeterinerAdSoyad = "Dr. Ayşe Demir";

    private static readonly (string Eposta, string AdSoyad)[] UyeHesaplari =
    [
        ("zeynep.kaya@ornek.com", "Zeynep Kaya"),
        ("emre.yildiz@ornek.com", "Emre Yıldız"),
        ("elif.sahin@ornek.com", "Elif Şahin")
    ];

    public static async Task BaslatAsync(IServiceProvider servisler)
    {
        var db = servisler.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();

        var rolYoneticisi = servisler.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var rol in Roller.Tumu)
        {
            if (!await rolYoneticisi.RoleExistsAsync(rol))
            {
                var sonuc = await rolYoneticisi.CreateAsync(new IdentityRole(rol));
                SonucKontrolEt(sonuc, $"Rol oluşturulamadı: {rol}");
            }
        }

        await CalismaSaatleriniHazirlaAsync(db);

        var kullaniciYoneticisi = servisler.GetRequiredService<UserManager<ApplicationUser>>();
        foreach (var (eposta, adSoyad) in AdminHesaplari)
            await HesapHazirlaAsync(kullaniciYoneticisi, eposta, adSoyad, Roller.Admin);

        var uyeIdleri = new List<string>();
        foreach (var (eposta, adSoyad) in UyeHesaplari)
            uyeIdleri.Add((await HesapHazirlaAsync(kullaniciYoneticisi, eposta, adSoyad, Roller.Uye)).Id);

        // Örnek veterinerin hesabı, veteriner kaydına bağlanır
        var veterinerHesabi = await HesapHazirlaAsync(
            kullaniciYoneticisi, VeterinerEposta, VeterinerAdSoyad, Roller.Veteriner);
        if (!await db.Veterinerler.AnyAsync(v => v.KullaniciId == veterinerHesabi.Id))
        {
            // Hesabı olmayan aynı adlı kayıt varsa onu bağla, yoksa yeni kayıt aç
            var kayit = await db.Veterinerler
                .FirstOrDefaultAsync(v => v.AdSoyad == VeterinerAdSoyad && v.KullaniciId == null);
            if (kayit is null)
                db.Veterinerler.Add(new Veteriner { AdSoyad = VeterinerAdSoyad, KullaniciId = veterinerHesabi.Id });
            else
                kayit.KullaniciId = veterinerHesabi.Id;
            await db.SaveChangesAsync();
        }

        await VeterinerBaslangicTanimlariniHazirlaAsync(db, veterinerHesabi.Id);
        await OrnekVeriSeed.EkleAsync(db, uyeIdleri, veterinerHesabi.Id);
    }

    // Örnek veterinerin müsaitlik saatleri, hizmetleri ve uzmanlık alanları. Her biri yalnızca boşsa eklenir;
    // admin sonradan düzenlediyse üzerine yazılmaz.
    private static async Task VeterinerBaslangicTanimlariniHazirlaAsync(ApplicationDbContext db, string kullaniciId)
    {
        var veteriner = await db.Veterinerler
            .Include(v => v.Musaitlikler)
            .Include(v => v.Hizmetler)
            .Include(v => v.Uzmanliklar)
            .FirstAsync(v => v.KullaniciId == kullaniciId);

        if (veteriner.Musaitlikler.Count == 0)
        {
            var haftaIci = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
            foreach (var gun in haftaIci)
                veteriner.Musaitlikler.Add(new Musaitlik { Gun = gun, Baslangic = new TimeOnly(9, 0), Bitis = new TimeOnly(17, 0) });

            // Klinik cumartesi de açık; hekim olmazsa o gün randevu alınamaz
            veteriner.Musaitlikler.Add(new Musaitlik { Gun = DayOfWeek.Saturday, Baslangic = new TimeOnly(10, 0), Bitis = new TimeOnly(15, 0) });
        }

        if (veteriner.Hizmetler.Count == 0)
        {
            string[] hizmetAdlari = ["Muayene", "Aşı", "Kısırlaştırma", "Diş temizliği"];
            veteriner.Hizmetler.AddRange(await db.Hizmetler.Where(h => hizmetAdlari.Contains(h.Ad)).ToListAsync());
        }

        if (veteriner.Uzmanliklar.Count == 0)
        {
            string[] uzmanlikAdlari = ["Küçük hayvan", "Cerrahi"];
            veteriner.Uzmanliklar.AddRange(await db.UzmanlikAlanlari.Where(u => uzmanlikAdlari.Contains(u.Ad)).ToListAsync());
        }

        await db.SaveChangesAsync();
    }

    // Klinik başlangıç çalışma saatleri. Yalnızca tablo boşsa eklenir; admin sonradan sildiği veya
    // değiştirdiği günler (örneğin kapalı bir gün) her açılışta geri gelmez.
    private static async Task CalismaSaatleriniHazirlaAsync(ApplicationDbContext db)
    {
        if (await db.CalismaSaatleri.AnyAsync())
            return;

        var haftaIci = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
        foreach (var gun in haftaIci)
            db.CalismaSaatleri.Add(new CalismaSaati { Gun = gun, Acilis = new TimeOnly(9, 0), Kapanis = new TimeOnly(18, 0) });

        db.CalismaSaatleri.Add(new CalismaSaati { Gun = DayOfWeek.Saturday, Acilis = new TimeOnly(10, 0), Kapanis = new TimeOnly(15, 0) });
        await db.SaveChangesAsync();
    }

    // Hesap yoksa oluşturur, rolü yoksa atar. Var olan hesabın parolasına dokunmaz.
    private static async Task<ApplicationUser> HesapHazirlaAsync(
        UserManager<ApplicationUser> kullaniciYoneticisi, string eposta, string adSoyad, string rol)
    {
        var kullanici = await kullaniciYoneticisi.FindByEmailAsync(eposta);
        if (kullanici is null)
        {
            kullanici = new ApplicationUser
            {
                UserName = eposta,
                Email = eposta,
                AdSoyad = adSoyad,
                EmailConfirmed = true
            };
            var sonuc = await kullaniciYoneticisi.CreateAsync(kullanici, "sau");
            SonucKontrolEt(sonuc, $"Hesap oluşturulamadı: {eposta}");
        }

        if (!await kullaniciYoneticisi.IsInRoleAsync(kullanici, rol))
        {
            var sonuc = await kullaniciYoneticisi.AddToRoleAsync(kullanici, rol);
            SonucKontrolEt(sonuc, $"{rol} rolü atanamadı: {eposta}");
        }

        return kullanici;
    }

    private static void SonucKontrolEt(IdentityResult sonuc, string mesaj)
    {
        if (sonuc.Succeeded)
            return;

        var hatalar = string.Join("; ", sonuc.Errors.Select(e => e.Description));
        throw new InvalidOperationException($"{mesaj} ({hatalar})");
    }
}
