using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

public class HomeController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var hizmetler = await db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        var saatler = await db.CalismaSaatleri.AsNoTracking().ToListAsync();
        return View(new AnaSayfaViewModel(hizmetler, saatler.OrderBy(c => c.HaftaSirasi).ToList()));
    }

    public async Task<IActionResult> Iletisim()
    {
        var saatler = await db.CalismaSaatleri.AsNoTracking().ToListAsync();
        return View(saatler.OrderBy(c => c.HaftaSirasi).ToList());
    }

    public IActionResult Hakkimizda()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error(int? id)
    {
        // id: HTTP durum kodu (ör. 404); beklenmeyen hatalarda boş gelir
        ViewBag.Bulunamadi = id == StatusCodes.Status404NotFound;
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
