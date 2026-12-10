using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

// Yönetim sayfalarına giden bağlantılar ve kliniğin özet sayıları
[Authorize(Roles = "Admin")]
public class AdminController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var bugun = DateTime.Today;
        var yarin = bugun.AddDays(1);

        var ozet = new AdminOzetiViewModel(
            BekleyenRandevu: await db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor),
            BugunkuRandevu: await db.Randevular.CountAsync(r =>
                r.Baslangic >= bugun && r.Baslangic < yarin
                && r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.Iptal),
            HizmetSayisi: await db.Hizmetler.CountAsync(),
            VeterinerSayisi: await db.Veterinerler.CountAsync(),
            UyeSayisi: await db.Users.CountAsync());

        return View(ozet);
    }
}
