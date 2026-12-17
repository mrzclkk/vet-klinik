using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Uye)]
public class EvcilHayvanlarController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        // Kartlarda sıradaki doz ve sıradaki randevu da gösterilir
        var simdi = DateTime.Now;
        var hayvanlar = await SahibinHayvanlari()
            .Include(h => h.AsiKayitlari)
            .Include(h => h.Randevular.Where(r => r.Baslangic >= simdi
                && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)))
            .ThenInclude(r => r.Hizmet)
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .ToListAsync();
        return View(hayvanlar);
    }

    public async Task<IActionResult> Details(int id)
    {
        var hayvan = await SahibinHayvanlari()
            .Include(h => h.AsiKayitlari)
            .Include(h => h.Randevular).ThenInclude(r => r.Veteriner)
            .Include(h => h.Randevular).ThenInclude(r => r.Hizmet)
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == id);
        return hayvan is null ? NotFound() : View(hayvan);
    }

    public IActionResult Create()
    {
        return View(new EvcilHayvan
        {
            DogumTarihi = DateOnly.FromDateTime(DateTime.Today)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan form)
    {
        if (!ModelState.IsValid)
            return View(form);

        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (kullaniciId is null)
            return Challenge();

        form.SahipId = kullaniciId;
        db.EvcilHayvanlar.Add(form);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Evcil hayvan eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await SahibinHayvanlari()
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == id);
        return hayvan is null ? NotFound() : View(hayvan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan form)
    {
        if (id != form.Id)
            return NotFound();

        if (!ModelState.IsValid)
            return View(form);

        var hayvan = await SahibinHayvanlari().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
            return NotFound();

        hayvan.Ad = form.Ad;
        hayvan.Tur = form.Tur;
        hayvan.Irk = form.Irk;
        hayvan.DogumTarihi = form.DogumTarihi;
        hayvan.Kilo = form.Kilo;
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Evcil hayvan güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await SahibinHayvanlari()
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
            return NotFound();

        ViewBag.IliskiliKaydiVar =
            await db.Randevular.AnyAsync(r => r.EvcilHayvanId == id)
            || await db.AsiKayitlari.AnyAsync(a => a.EvcilHayvanId == id);
        return View(hayvan);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvan = await SahibinHayvanlari().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
            return NotFound();

        if (await db.Randevular.AnyAsync(r => r.EvcilHayvanId == id)
            || await db.AsiKayitlari.AnyAsync(a => a.EvcilHayvanId == id))
        {
            TempData["Uyari"] = "Aşı veya randevu kaydı olan evcil hayvan silinemez.";
            return RedirectToAction(nameof(Index));
        }

        db.EvcilHayvanlar.Remove(hayvan);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Evcil hayvan silindi.";
        return RedirectToAction(nameof(Index));
    }

    private IQueryable<EvcilHayvan> SahibinHayvanlari()
    {
        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return db.EvcilHayvanlar.Where(h => h.SahipId == kullaniciId);
    }
}
