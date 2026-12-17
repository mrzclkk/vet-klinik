using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

// Admin tüm hesapları görür, yalnızca üye hesaplarını silebilir
[Authorize(Roles = Roller.Admin)]
public class KullanicilarController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> kullaniciYoneticisi) : Controller
{
    public async Task<IActionResult> Index()
    {
        var kullanicilar = await KullaniciSatirlari(db.Users).ToListAsync();
        // Türkçe harfler doğru sıralansın diye sıralama bellekte yapılır
        return View(kullanicilar.OrderBy(k => k.AdSoyad).ToList());
    }

    public async Task<IActionResult> Delete(string id)
    {
        var kullanici = await KullaniciSatirlari(db.Users.Where(u => u.Id == id)).FirstOrDefaultAsync();
        return kullanici is null ? NotFound() : View(kullanici);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var satir = await KullaniciSatirlari(db.Users.Where(u => u.Id == id)).FirstOrDefaultAsync();
        var kullanici = await kullaniciYoneticisi.FindByIdAsync(id);
        if (satir is null || kullanici is null)
            return NotFound();

        // Silinemiyorsa nedeni onay sayfasında yazar
        if (satir.SilinememeNedeni is not null)
            return RedirectToAction(nameof(Delete), new { id });

        // Kaydı olmayan evcil hayvanları da hesapla birlikte silinir
        var sonuc = await kullaniciYoneticisi.DeleteAsync(kullanici);
        if (!sonuc.Succeeded)
        {
            TempData["Hata"] = "Kullanıcı silinemedi: " + string.Join(" ", sonuc.Errors.Select(e => e.Description));
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["Mesaj"] = $"{satir.AdSoyad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Rol, hayvan ve kayıt sayılarıyla birlikte tek sorgu
    private IQueryable<KullaniciSatiri> KullaniciSatirlari(IQueryable<ApplicationUser> kullanicilar) =>
        kullanicilar.Select(u => new KullaniciSatiri(
            u.Id,
            u.AdSoyad,
            u.Email ?? "",
            db.UserRoles
                .Where(ur => ur.UserId == u.Id)
                .Join(db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name)
                .FirstOrDefault() ?? Roller.Uye,
            db.Veterinerler.Where(v => v.KullaniciId == u.Id).Select(v => (int?)v.Id).FirstOrDefault(),
            u.EvcilHayvanlar.Count,
            db.Randevular.Count(r => r.EvcilHayvan!.SahipId == u.Id),
            db.AsiKayitlari.Count(a => a.EvcilHayvan!.SahipId == u.Id)));
}
