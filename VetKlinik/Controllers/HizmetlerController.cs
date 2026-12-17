using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

public class HizmetlerController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var hizmetler = await db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        return View(hizmetler);
    }

    public async Task<IActionResult> Details(int id)
    {
        var hizmet = await db.Hizmetler
            .Include(h => h.Veterinerler).ThenInclude(v => v.Uzmanliklar)
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == id);
        return hizmet is null ? NotFound() : View(hizmet);
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Create()
    {
        return View(new Hizmet { SureDakika = 30 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([Bind("Ad,SureDakika,Ucret")] Hizmet hizmet)
    {
        if (!ModelState.IsValid)
            return View(hizmet);

        db.Hizmetler.Add(hizmet);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        return hizmet is null ? NotFound() : View(hizmet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,SureDakika,Ucret")] Hizmet form)
    {
        if (id != form.Id)
            return NotFound();

        if (!ModelState.IsValid)
            return View(form);

        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return NotFound();

        hizmet.Ad = form.Ad;
        hizmet.SureDakika = form.SureDakika;
        hizmet.Ucret = form.Ucret;
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return NotFound();

        ViewBag.RandevusuVar = await db.Randevular.AnyAsync(r => r.HizmetId == id);
        return View(hizmet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return NotFound();

        // Randevusu olan hizmet silinemez
        if (await db.Randevular.AnyAsync(r => r.HizmetId == id))
            return RedirectToAction(nameof(Delete), new { id });

        db.Hizmetler.Remove(hizmet);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }
}
