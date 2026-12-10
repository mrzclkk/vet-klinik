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

        var kullaniciYoneticisi = servisler.GetRequiredService<UserManager<ApplicationUser>>();
        foreach (var (eposta, adSoyad) in AdminHesaplari)
        {
            var admin = await kullaniciYoneticisi.FindByEmailAsync(eposta);
            if (admin is null)
            {
                admin = new ApplicationUser
                {
                    UserName = eposta,
                    Email = eposta,
                    AdSoyad = adSoyad,
                    EmailConfirmed = true
                };
                var sonuc = await kullaniciYoneticisi.CreateAsync(admin, "sau");
                SonucKontrolEt(sonuc, $"Admin hesabı oluşturulamadı: {eposta}");
            }

            if (!await kullaniciYoneticisi.IsInRoleAsync(admin, Roller.Admin))
            {
                var sonuc = await kullaniciYoneticisi.AddToRoleAsync(admin, Roller.Admin);
                SonucKontrolEt(sonuc, $"Admin rolü atanamadı: {eposta}");
            }
        }
    }

    private static void SonucKontrolEt(IdentityResult sonuc, string mesaj)
    {
        if (sonuc.Succeeded)
            return;

        var hatalar = string.Join("; ", sonuc.Errors.Select(e => e.Description));
        throw new InvalidOperationException($"{mesaj} ({hatalar})");
    }
}
