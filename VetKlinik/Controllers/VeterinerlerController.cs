using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

public class VeterinerlerController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var veterinerler = await db.Veterinerler
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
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
        var form = new VeterinerFormViewModel();
        await SecenekleriDoldurAsync(form);
        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(VeterinerFormViewModel form)
    {
        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync(form);
            return View(form);
        }

        var veteriner = new Veteriner();
        await FormuAktarAsync(form, veteriner);
        db.Veterinerler.Add(veteriner);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Veteriner eklendi.";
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

        db.Veterinerler.Remove(veteriner);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Veteriner silindi.";
        return RedirectToAction(nameof(Index));
    }

    private Task<Veteriner?> VeterinerGetirAsync(int id) =>
        db.Veterinerler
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
