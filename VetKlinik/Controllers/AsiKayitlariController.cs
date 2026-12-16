using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Admin + "," + Roller.Veteriner + "," + Roller.Uye)]
public class AsiKayitlariController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index(int? evcilHayvanId)
    {
        if (evcilHayvanId is not null
            && !await YetkiliHayvanlar().AnyAsync(h => h.Id == evcilHayvanId))
            return NotFound();

        var kayitlar = KapsamliKayitlar();
        if (evcilHayvanId is not null)
            kayitlar = kayitlar.Where(a => a.EvcilHayvanId == evcilHayvanId);

        return View(await kayitlar
            .AsNoTracking()
            .OrderByDescending(a => a.YapildigiTarih)
            .ThenBy(a => a.AsiAdi)
            .ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var kayit = await KapsamliKayitlar()
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id);
        if (kayit is null)
            return NotFound();

        // Aynı aşı sonradan yeniden yapıldıysa bu kaydın dozu artık beklenmez
        ViewBag.SonrakiDozYapildi = await db.AsiKayitlari.AnyAsync(a =>
            a.EvcilHayvanId == kayit.EvcilHayvanId && a.AsiAdi == kayit.AsiAdi
            && a.YapildigiTarih > kayit.YapildigiTarih);
        return View(kayit);
    }

    public async Task<IActionResult> Create(int? evcilHayvanId)
    {
        if (evcilHayvanId is not null
            && !await YetkiliHayvanlar().AnyAsync(h => h.Id == evcilHayvanId))
            return NotFound();

        var form = new AsiKaydi
        {
            EvcilHayvanId = evcilHayvanId ?? 0,
            YapildigiTarih = DateOnly.FromDateTime(DateTime.Today)
        };
        await HayvanSecenekleriniDoldurAsync(form);
        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("EvcilHayvanId,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi form)
    {
        if (!await YetkiliHayvanlar().AnyAsync(h => h.Id == form.EvcilHayvanId))
            ModelState.AddModelError(nameof(form.EvcilHayvanId), "Bu hayvan için işlem yapma yetkiniz yok.");

        if (!ModelState.IsValid)
        {
            await HayvanSecenekleriniDoldurAsync(form);
            return View(form);
        }

        db.AsiKayitlari.Add(form);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Aşı kaydı eklendi.";
        return RedirectToAction(nameof(Index), new { evcilHayvanId = form.EvcilHayvanId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var kayit = await KapsamliKayitlar()
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id);
        if (kayit is null)
            return NotFound();

        await HayvanSecenekleriniDoldurAsync(kayit);
        return View(kayit);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id, [Bind("Id,EvcilHayvanId,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi form)
    {
        if (id != form.Id)
            return NotFound();

        var kayit = await KapsamliKayitlar().FirstOrDefaultAsync(a => a.Id == id);
        if (kayit is null)
            return NotFound();

        if (!await YetkiliHayvanlar().AnyAsync(h => h.Id == form.EvcilHayvanId))
            ModelState.AddModelError(nameof(form.EvcilHayvanId), "Bu hayvan için işlem yapma yetkiniz yok.");

        if (!ModelState.IsValid)
        {
            await HayvanSecenekleriniDoldurAsync(form);
            return View(form);
        }

        kayit.EvcilHayvanId = form.EvcilHayvanId;
        kayit.AsiAdi = form.AsiAdi;
        kayit.YapildigiTarih = form.YapildigiTarih;
        kayit.SonrakiDozTarihi = form.SonrakiDozTarihi;
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Index), new { evcilHayvanId = kayit.EvcilHayvanId });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var kayit = await KapsamliKayitlar()
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id);
        return kayit is null ? NotFound() : View(kayit);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var kayit = await KapsamliKayitlar().FirstOrDefaultAsync(a => a.Id == id);
        if (kayit is null)
            return NotFound();

        var evcilHayvanId = kayit.EvcilHayvanId;
        db.AsiKayitlari.Remove(kayit);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Index), new { evcilHayvanId });
    }

    private IQueryable<AsiKaydi> KapsamliKayitlar()
    {
        var kayitlar = db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .ThenInclude(h => h!.Sahip);

        if (TumHayvanlariGorebilirMi())
            return kayitlar;

        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return kayitlar.Where(a => a.EvcilHayvan!.SahipId == kullaniciId);
    }

    private IQueryable<EvcilHayvan> YetkiliHayvanlar()
    {
        var hayvanlar = db.EvcilHayvanlar.AsQueryable();
        if (TumHayvanlariGorebilirMi())
            return hayvanlar;

        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return hayvanlar.Where(h => h.SahipId == kullaniciId);
    }

    private bool TumHayvanlariGorebilirMi() =>
        User.IsInRole(Roller.Admin) || User.IsInRole(Roller.Veteriner);

    private async Task HayvanSecenekleriniDoldurAsync(AsiKaydi form)
    {
        var tumHayvanlarGorunur = TumHayvanlariGorebilirMi();
        var hayvanlar = await YetkiliHayvanlar()
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .Select(h => new { h.Id, h.Ad, SahipAdi = h.Sahip!.AdSoyad })
            .ToListAsync();

        ViewBag.EvcilHayvanlar = hayvanlar.Select(h => new SelectListItem
        {
            Value = h.Id.ToString(),
            Text = tumHayvanlarGorunur ? $"{h.Ad} ({h.SahipAdi})" : h.Ad,
            Selected = h.Id == form.EvcilHayvanId
        }).ToList();
    }
}
