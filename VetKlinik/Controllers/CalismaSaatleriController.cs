using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

public class CalismaSaatleriController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var saatler = await db.CalismaSaatleri.ToListAsync();
        // DayOfWeek Pazar ile başlar; liste Pazartesi ile başlasın
        return View(saatler.OrderBy(c => ((int)c.Gun + 6) % 7).ToList());
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Create()
    {
        GunListesiniHazirla();
        return View(new CalismaSaati
        {
            Gun = DayOfWeek.Monday,
            Acilis = new TimeOnly(9, 0),
            Kapanis = new TimeOnly(18, 0)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([Bind("Gun,Acilis,Kapanis")] CalismaSaati saat)
    {
        await GunTekrariniKontrolEtAsync(saat);
        if (!ModelState.IsValid)
        {
            GunListesiniHazirla();
            return View(saat);
        }

        db.CalismaSaatleri.Add(saat);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Çalışma saati eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var saat = await db.CalismaSaatleri.FindAsync(id);
        if (saat is null)
            return NotFound();

        GunListesiniHazirla();
        return View(saat);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Gun,Acilis,Kapanis")] CalismaSaati form)
    {
        if (id != form.Id)
            return NotFound();

        await GunTekrariniKontrolEtAsync(form);
        if (!ModelState.IsValid)
        {
            GunListesiniHazirla();
            return View(form);
        }

        var saat = await db.CalismaSaatleri.FindAsync(id);
        if (saat is null)
            return NotFound();

        saat.Gun = form.Gun;
        saat.Acilis = form.Acilis;
        saat.Kapanis = form.Kapanis;
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Çalışma saati güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var saat = await db.CalismaSaatleri.FindAsync(id);
        return saat is null ? NotFound() : View(saat);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var saat = await db.CalismaSaatleri.FindAsync(id);
        if (saat is null)
            return NotFound();

        db.CalismaSaatleri.Remove(saat);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Çalışma saati silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Bir güne tek kayıt girilebilir
    private async Task GunTekrariniKontrolEtAsync(CalismaSaati saat)
    {
        if (await db.CalismaSaatleri.AnyAsync(c => c.Gun == saat.Gun && c.Id != saat.Id))
            ModelState.AddModelError(nameof(saat.Gun), "Bu gün için zaten bir kayıt var.");
    }

    private void GunListesiniHazirla()
    {
        var gunAdlari = CultureInfo.CurrentCulture.DateTimeFormat;
        ViewBag.Gunler = Enum.GetValues<DayOfWeek>()
            .OrderBy(g => ((int)g + 6) % 7)
            .Select(g => new SelectListItem(gunAdlari.GetDayName(g), g.ToString()))
            .ToList();
    }
}
