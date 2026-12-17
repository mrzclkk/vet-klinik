using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

// Admin tüm randevuları, Veteriner yalnızca kendi randevularını yönetir.
[Authorize(Roles = "Admin,Veteriner")]
public class RandevuYonetimController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index(RandevuDurumu? durum)
    {
        var randevular = KapsamliSorgu();
        if (durum is not null)
            randevular = randevular.Where(r => r.Durum == durum);

        ViewBag.Durum = durum;
        // Süzgeç düğmelerindeki sayılar
        ViewBag.Sayilar = await KapsamliSorgu()
            .GroupBy(r => r.Durum)
            .ToDictionaryAsync(g => g.Key, g => g.Count());
        var liste = await randevular
            .AsNoTracking()
            .OrderByDescending(r => r.Baslangic)
            .ToListAsync();
        return View(liste);
    }

    public async Task<IActionResult> Details(int id)
    {
        var randevu = await KapsamliSorgu().AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        return randevu is null ? NotFound() : View(randevu);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id)
    {
        return await DurumDegistirAsync(id, RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi, "Randevu onaylandı.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id)
    {
        return await DurumDegistirAsync(id, RandevuDurumu.Bekliyor, RandevuDurumu.Reddedildi, "Randevu reddedildi.");
    }

    public async Task<IActionResult> Tamamla(int id)
    {
        var randevu = await KapsamliSorgu().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
            return NotFound();

        if (randevu.Durum != RandevuDurumu.Onaylandi)
            return Uyar(id, "Yalnızca onaylanmış randevu tamamlanabilir.");

        ViewBag.Randevu = randevu;
        return View(new MuayeneNotuFormViewModel { Id = id, MuayeneNotu = randevu.MuayeneNotu ?? "" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Tamamla(int id, [Bind("Id,MuayeneNotu")] MuayeneNotuFormViewModel form)
    {
        if (id != form.Id)
            return NotFound();

        var randevu = await KapsamliSorgu().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
            return NotFound();

        if (randevu.Durum != RandevuDurumu.Onaylandi)
            return Uyar(id, "Yalnızca onaylanmış randevu tamamlanabilir.");

        if (!ModelState.IsValid)
        {
            ViewBag.Randevu = randevu;
            return View(form);
        }

        randevu.MuayeneNotu = form.MuayeneNotu.Trim();
        randevu.Durum = RandevuDurumu.Tamamlandi;
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Randevu tamamlandı, muayene notu kaydedildi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var randevu = await KapsamliSorgu().AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        return randevu is null ? NotFound() : View(randevu);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var randevu = await db.Randevular.FindAsync(id);
        if (randevu is null)
            return NotFound();

        db.Randevular.Remove(randevu);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Randevu silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Giriş yapan kişinin görebileceği randevular.
    // Admin hepsini görür; Veteriner yalnızca kendi hesabına bağlı hekimin randevularını.
    // Kapsam dışındaki randevu hiç bulunamaz, bu yüzden başka hekimin randevusuna id ile gidilince 404 döner.
    private IQueryable<Randevu> KapsamliSorgu()
    {
        var sorgu = db.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .AsQueryable();

        if (User.IsInRole("Admin"))
            return sorgu;

        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return sorgu.Where(r => r.Veteriner!.KullaniciId == kullaniciId);
    }

    private async Task<IActionResult> DurumDegistirAsync(
        int id, RandevuDurumu beklenen, RandevuDurumu yeni, string mesaj)
    {
        var randevu = await KapsamliSorgu().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
            return NotFound();

        if (randevu.Durum != beklenen)
            return Uyar(id, "Bu randevu artık onay beklemiyor, işlem yapılamaz.");

        randevu.Durum = yeni;
        await db.SaveChangesAsync();
        TempData["Mesaj"] = mesaj;
        return RedirectToAction(nameof(Details), new { id });
    }

    private IActionResult Uyar(int id, string uyari)
    {
        TempData["Uyari"] = uyari;
        return RedirectToAction(nameof(Details), new { id });
    }
}
