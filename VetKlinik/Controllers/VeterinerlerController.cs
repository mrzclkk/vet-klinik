using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

public class VeterinerlerController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> kullaniciYoneticisi) : Controller
{
    public async Task<IActionResult> Index()
    {
        var veterinerler = await db.Veterinerler
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .AsNoTracking()
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
        return View(veterinerler);
    }

    public async Task<IActionResult> Details(int id)
    {
        var veteriner = await VeterinerGetirAsync(id);
        if (veteriner is null)
            return NotFound();

        await db.Entry(veteriner).Collection(v => v.Musaitlikler).LoadAsync();
        return View(veteriner);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create()
    {
        var form = new VeterinerOlusturViewModel();
        await SecenekleriDoldurAsync(form);
        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(VeterinerOlusturViewModel form)
    {
        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync(form);
            return View(form);
        }

        // Hesap, rol ve veteriner kaydı birlikte oluşur; biri başarısız olursa hiçbiri kalmaz
        await using var islem = await db.Database.BeginTransactionAsync();

        var eposta = form.Eposta.Trim();
        var kullanici = new ApplicationUser
        {
            UserName = eposta,
            Email = eposta,
            AdSoyad = form.AdSoyad.Trim(),
            EmailConfirmed = true
        };

        var hesapSonucu = await kullaniciYoneticisi.CreateAsync(kullanici, form.Parola);
        if (!hesapSonucu.Succeeded)
            return await HesapHatasiyla(form, hesapSonucu);

        var rolSonucu = await kullaniciYoneticisi.AddToRoleAsync(kullanici, Roller.Veteriner);
        if (!rolSonucu.Succeeded)
            return await HesapHatasiyla(form, rolSonucu);

        var veteriner = new Veteriner { KullaniciId = kullanici.Id };
        await FormuAktarAsync(form, veteriner);
        db.Veterinerler.Add(veteriner);
        await db.SaveChangesAsync();
        await islem.CommitAsync();

        TempData["Mesaj"] = "Veteriner ve giriş hesabı eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var veteriner = await VeterinerGetirAsync(id);
        if (veteriner is null)
            return NotFound();

        var form = new VeterinerFormViewModel
        {
            Id = veteriner.Id,
            AdSoyad = veteriner.AdSoyad,
            UzmanlikIdleri = veteriner.Uzmanliklar.Select(u => u.Id).ToList(),
            HizmetIdleri = veteriner.Hizmetler.Select(h => h.Id).ToList()
        };
        await SecenekleriDoldurAsync(form);
        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id, VeterinerFormViewModel form)
    {
        if (id != form.Id)
            return NotFound();

        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync(form);
            return View(form);
        }

        var veteriner = await VeterinerGetirAsync(id);
        if (veteriner is null)
            return NotFound();

        await FormuAktarAsync(form, veteriner);

        // Giriş hesabındaki görünen ad da hekimin adıyla aynı kalsın
        if (veteriner.KullaniciId is not null)
        {
            var kullanici = await kullaniciYoneticisi.FindByIdAsync(veteriner.KullaniciId);
            if (kullanici is not null)
                kullanici.AdSoyad = veteriner.AdSoyad;
        }

        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Veteriner güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var veteriner = await VeterinerGetirAsync(id);
        if (veteriner is null)
            return NotFound();

        ViewBag.RandevusuVar = await db.Randevular.AnyAsync(r => r.VeterinerId == id);
        return View(veteriner);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var veteriner = await db.Veterinerler.FindAsync(id);
        if (veteriner is null)
            return NotFound();

        // Randevusu olan hekim silinemez
        if (await db.Randevular.AnyAsync(r => r.VeterinerId == id))
            return RedirectToAction(nameof(Delete), new { id });

        await using var islem = await db.Database.BeginTransactionAsync();

        db.Veterinerler.Remove(veteriner);
        await db.SaveChangesAsync();

        // Hekimin giriş hesabı da kalkar; yoksa silinmiş hekim sisteme girmeye devam ederdi
        if (veteriner.KullaniciId is not null)
        {
            var kullanici = await kullaniciYoneticisi.FindByIdAsync(veteriner.KullaniciId);
            if (kullanici is not null)
            {
                var silmeSonucu = await kullaniciYoneticisi.DeleteAsync(kullanici);
                if (!silmeSonucu.Succeeded)
                {
                    // Commit edilmeden çıkılır; işlem geri alınır, veteriner kaydı yerinde kalır
                    await islem.RollbackAsync();
                    TempData["Hata"] = "Giriş hesabı silinemediği için veteriner silinmedi: "
                        + string.Join(" ", silmeSonucu.Errors.Select(e => e.Description));
                    return RedirectToAction(nameof(Delete), new { id });
                }
            }
        }

        await islem.CommitAsync();
        TempData["Mesaj"] = "Veteriner silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> HesapHatasiyla(VeterinerOlusturViewModel form, IdentityResult sonuc)
    {
        foreach (var hata in sonuc.Errors)
        {
            var alan = hata.Code.Contains("Email") || hata.Code.Contains("UserName") ? nameof(form.Eposta)
                : hata.Code.Contains("Password") ? nameof(form.Parola)
                : string.Empty;
            ModelState.AddModelError(alan, HataMesajiniCevir(hata));
        }

        await SecenekleriDoldurAsync(form);
        return View(form);
    }

    private static string HataMesajiniCevir(IdentityError hata) => hata.Code switch
    {
        "DuplicateEmail" or "DuplicateUserName" => "Bu e-posta ile kayıtlı bir hesap zaten var.",
        "InvalidEmail" or "InvalidUserName" => "Geçerli bir e-posta adresi girin.",
        "PasswordTooShort" => "Parola en az 3 karakter olmalıdır.",
        _ => hata.Description
    };

    private Task<Veteriner?> VeterinerGetirAsync(int id) =>
        db.Veterinerler
            .Include(v => v.Kullanici)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);

    private async Task FormuAktarAsync(VeterinerFormViewModel form, Veteriner veteriner)
    {
        veteriner.AdSoyad = form.AdSoyad;
        veteriner.Uzmanliklar = await db.UzmanlikAlanlari
            .Where(u => form.UzmanlikIdleri.Contains(u.Id))
            .ToListAsync();
        veteriner.Hizmetler = await db.Hizmetler
            .Where(h => form.HizmetIdleri.Contains(h.Id))
            .ToListAsync();
    }

    private async Task SecenekleriDoldurAsync(VeterinerFormViewModel form)
    {
        form.TumUzmanliklar = await db.UzmanlikAlanlari.OrderBy(u => u.Ad).ToListAsync();
        form.TumHizmetler = await db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
    }
}
