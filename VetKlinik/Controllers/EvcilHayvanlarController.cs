using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Uye)]
public class EvcilHayvanlarController(ApplicationDbContext db, FotografService fotografService) : Controller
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
        [Bind("Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan form, IFormFile? fotograf)
    {
        await FotografiDogrulaAsync(fotograf);
        if (!ModelState.IsValid)
            return View(form);

        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (kullaniciId is null)
            return Challenge();

        form.SahipId = kullaniciId;
        if (fotograf is { Length: > 0 })
            form.FotografYolu = await fotografService.KaydetAsync(fotograf);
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
        int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan form,
        IFormFile? fotograf, bool fotografiKaldir)
    {
        if (id != form.Id)
            return NotFound();

        var hayvan = await SahibinHayvanlari().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
            return NotFound();

        await FotografiDogrulaAsync(fotograf);
        if (!ModelState.IsValid)
        {
            // Form yeniden gösterilirken mevcut fotoğraf da görünsün
            form.FotografYolu = hayvan.FotografYolu;
            return View(form);
        }

        hayvan.Ad = form.Ad;
        hayvan.Tur = form.Tur;
        hayvan.Irk = form.Irk;
        hayvan.DogumTarihi = form.DogumTarihi;
        hayvan.Kilo = form.Kilo;

        // Yeni fotoğraf seçildiyse eskisinin yerine geçer; eski dosya kayıttan sonra silinir
        var eskiFotograf = hayvan.FotografYolu;
        if (fotograf is { Length: > 0 })
            hayvan.FotografYolu = await fotografService.KaydetAsync(fotograf);
        else if (fotografiKaldir)
            hayvan.FotografYolu = null;

        await db.SaveChangesAsync();
        if (eskiFotograf != hayvan.FotografYolu)
            fotografService.Sil(eskiFotograf);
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
        fotografService.Sil(hayvan.FotografYolu);
        TempData["Mesaj"] = "Evcil hayvan silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Fotoğraf isteğe bağlıdır; seçildiyse boyutu ve türü denetlenir
    private async Task FotografiDogrulaAsync(IFormFile? fotograf)
    {
        if (fotograf is { Length: > 0 } && await fotografService.DogrulaAsync(fotograf) is string hata)
            ModelState.AddModelError("fotograf", hata);
    }

    private IQueryable<EvcilHayvan> SahibinHayvanlari()
    {
        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return db.EvcilHayvanlar.Where(h => h.SahipId == kullaniciId);
    }
}
