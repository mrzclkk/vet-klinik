using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

// Müsaitlik saatleri veterinerin detay sayfasında listelenir; buradan yalnızca yönetilir.
[Authorize(Roles = "Admin")]
public class MusaitliklerController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Create(int veterinerId)
    {
        var musaitlik = new Musaitlik
        {
            VeterinerId = veterinerId,
            Gun = DayOfWeek.Monday,
            Baslangic = new TimeOnly(9, 0),
            Bitis = new TimeOnly(17, 0)
        };
        return await FormGosterAsync(musaitlik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("VeterinerId,Gun,Baslangic,Bitis")] Musaitlik musaitlik)
    {
        await KurallariKontrolEtAsync(musaitlik);
        if (!ModelState.IsValid)
            return await FormGosterAsync(musaitlik);

        db.Musaitlikler.Add(musaitlik);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Müsaitlik saati eklendi.";
        return VeterinerSayfasi(musaitlik.VeterinerId);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var musaitlik = await db.Musaitlikler.FindAsync(id);
        return musaitlik is null ? NotFound() : await FormGosterAsync(musaitlik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Gun,Baslangic,Bitis")] Musaitlik form)
    {
        if (id != form.Id)
            return NotFound();

        var musaitlik = await db.Musaitlikler.FindAsync(id);
        if (musaitlik is null)
            return NotFound();

        // Kaydın hangi hekime ait olduğu formdan değil, veritabanından alınır
        form.VeterinerId = musaitlik.VeterinerId;
        await KurallariKontrolEtAsync(form);
        if (!ModelState.IsValid)
            return await FormGosterAsync(form);

        musaitlik.Gun = form.Gun;
        musaitlik.Baslangic = form.Baslangic;
        musaitlik.Bitis = form.Bitis;
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Müsaitlik saati güncellendi.";
        return VeterinerSayfasi(musaitlik.VeterinerId);
    }

    public async Task<IActionResult> Delete(int id)
    {
        var musaitlik = await db.Musaitlikler
            .Include(m => m.Veteriner)
            .FirstOrDefaultAsync(m => m.Id == id);
        return musaitlik is null ? NotFound() : View(musaitlik);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var musaitlik = await db.Musaitlikler.FindAsync(id);
        if (musaitlik is null)
            return NotFound();

        db.Musaitlikler.Remove(musaitlik);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Müsaitlik saati silindi.";
        return VeterinerSayfasi(musaitlik.VeterinerId);
    }

    private async Task KurallariKontrolEtAsync(Musaitlik yeni)
    {
        // Girişler zaten hatalıysa (boş saat vb.) kural kontrolü yanıltıcı mesaj üretmesin
        if (!ModelState.IsValid)
            return;

        if (!await db.Veterinerler.AnyAsync(v => v.Id == yeni.VeterinerId))
        {
            ModelState.AddModelError("", "Veteriner bulunamadı.");
            return;
        }

        // 1) Klinik çalışma saatleri içinde olmalı
        var klinik = await db.CalismaSaatleri.FirstOrDefaultAsync(c => c.Gun == yeni.Gun);
        if (klinik is null)
        {
            ModelState.AddModelError(nameof(yeni.Gun), "Klinik bu gün kapalı.");
            return;
        }

        if (yeni.Baslangic < klinik.Acilis || yeni.Bitis > klinik.Kapanis)
        {
            ModelState.AddModelError("",
                $"Saatler klinik çalışma saatleri ({klinik.Acilis:HH:mm}–{klinik.Kapanis:HH:mm}) içinde olmalıdır.");
        }

        // 2) Aynı hekimin aynı gündeki aralıkları çakışmamalı
        var ayniGun = await db.Musaitlikler
            .AsNoTracking()
            .Where(m => m.VeterinerId == yeni.VeterinerId && m.Gun == yeni.Gun && m.Id != yeni.Id)
            .ToListAsync();

        var cakisan = ayniGun.FirstOrDefault(m => yeni.Baslangic < m.Bitis && m.Baslangic < yeni.Bitis);
        if (cakisan is not null)
        {
            ModelState.AddModelError("",
                $"Bu aralık mevcut bir müsaitlikle ({cakisan.Baslangic:HH:mm}–{cakisan.Bitis:HH:mm}) çakışıyor.");
        }
    }

    private async Task<IActionResult> FormGosterAsync(Musaitlik musaitlik)
    {
        var veteriner = await db.Veterinerler.FindAsync(musaitlik.VeterinerId);
        if (veteriner is null)
            return NotFound();

        var klinikSaatleri = await db.CalismaSaatleri.ToListAsync();
        ViewBag.VeterinerAdi = veteriner.AdSoyad;
        ViewBag.KlinikSaatleri = klinikSaatleri.OrderBy(c => c.HaftaSirasi).ToList();
        return View(musaitlik);
    }

    private RedirectToActionResult VeterinerSayfasi(int veterinerId) =>
        RedirectToAction("Details", "Veterinerler", new { id = veterinerId });
}
