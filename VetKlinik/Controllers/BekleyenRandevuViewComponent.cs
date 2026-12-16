using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

// Menüdeki "Randevular" bağlantısının yanındaki bekleyen randevu sayısı.
// Admin hepsini, Veteriner yalnızca kendi randevularını sayar.
public class BekleyenRandevuViewComponent(ApplicationDbContext db) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var sorgu = db.Randevular.Where(r => r.Durum == RandevuDurumu.Bekliyor);

        if (!UserClaimsPrincipal.IsInRole("Admin"))
        {
            var kullaniciId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
            sorgu = sorgu.Where(r => r.Veteriner!.KullaniciId == kullaniciId);
        }

        return View("~/Views/Shared/_BekleyenRandevu.cshtml", await sorgu.CountAsync());
    }
}
