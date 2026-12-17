using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Uye)]
public class RandevularController(ApplicationDbContext db, IRandevuService randevuService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var randevular = await KullanicininRandevulari()
            .AsNoTracking()
            .OrderByDescending(r => r.Baslangic)
            .ToListAsync();
        return View(randevular);
    }

    public async Task<IActionResult> Details(int id)
    {
        var randevu = await KullanicininRandevulari()
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);
        return randevu is null ? NotFound() : View(randevu);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? hizmetId, int? evcilHayvanId)
    {
        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (kullaniciId is null)
            return Challenge();

        var model = new RandevuOlusturViewModel
        {
            Hayvanlar = await db.EvcilHayvanlar
                .AsNoTracking()
                .Where(h => h.SahipId == kullaniciId)
                .OrderBy(h => h.Ad)
                .ToListAsync(),
            Hizmetler = await db.Hizmetler
                .AsNoTracking()
                .OrderBy(h => h.Ad)
                .ToListAsync(),
            CalismaSaatleri = await db.CalismaSaatleri.AsNoTracking().ToListAsync()
        };

        // Listede olmayan (başkasının hayvanı, silinmiş hizmet) numaralar sessizce yok sayılır
        model.SeciliHizmetId = model.Hizmetler.Any(h => h.Id == hizmetId) ? hizmetId : null;
        model.SeciliHayvanId = model.Hayvanlar.Any(h => h.Id == evcilHayvanId) ? evcilHayvanId : null;

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var randevu = await KullanicininRandevulari()
            .FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
            return NotFound();

        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return UyariyaYonlendir(id, "Yalnızca bekleyen randevu düzenlenebilir.");

        return View(await DuzenlemeFormuAsync(randevu));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id, [Bind("Id,VeterinerId,Baslangic")] RandevuDuzenleViewModel form)
    {
        if (id != form.Id)
            return NotFound();

        var randevu = await KullanicininRandevulari()
            .FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
            return NotFound();

        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return UyariyaYonlendir(id, "Yalnızca bekleyen randevu düzenlenebilir.");

        if (!ModelState.IsValid)
            return View(await DuzenlemeFormuAsync(randevu, form.VeterinerId, form.Baslangic));

        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (kullaniciId is null)
            return Challenge();

        var sonuc = await randevuService.GuncelleAsync(
            id, form.VeterinerId!.Value, form.Baslangic!.Value, kullaniciId);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError("", sonuc.Hata ?? "Randevu güncellenemedi.");
            return View(await DuzenlemeFormuAsync(randevu, form.VeterinerId, form.Baslangic));
        }

        TempData["Mesaj"] = "Randevunuz güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IptalEt(int id)
    {
        var randevu = await KullanicininRandevulari()
            .FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
            return NotFound();

        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return UyariyaYonlendir(id, "Yalnızca bekleyen randevu iptal edilebilir.");

        randevu.Durum = RandevuDurumu.Iptal;
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Randevunuz iptal edildi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private IQueryable<Randevu> KullanicininRandevulari()
    {
        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return db.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .Where(r => r.EvcilHayvan!.SahipId == kullaniciId);
    }

    private async Task<RandevuDuzenleViewModel> DuzenlemeFormuAsync(
        Randevu randevu, int? seciliVeterinerId = null, DateTime? seciliBaslangic = null) =>
        new()
        {
            Id = randevu.Id,
            HizmetId = randevu.HizmetId,
            HizmetAdi = randevu.Hizmet?.Ad ?? "",
            HayvanAdi = randevu.EvcilHayvan?.Ad ?? "",
            MevcutVeterinerId = randevu.VeterinerId,
            MevcutVeterinerAdi = randevu.Veteriner?.AdSoyad ?? "",
            MevcutBaslangic = randevu.Baslangic,
            VeterinerId = seciliVeterinerId ?? randevu.VeterinerId,
            Baslangic = seciliBaslangic ?? randevu.Baslangic,
            SeciliGun = (seciliBaslangic ?? randevu.Baslangic).Date,
            CalismaSaatleri = await db.CalismaSaatleri.AsNoTracking().ToListAsync()
        };

    private IActionResult UyariyaYonlendir(int id, string uyari)
    {
        TempData["Uyari"] = uyari;
        return RedirectToAction(nameof(Details), new { id });
    }
}
