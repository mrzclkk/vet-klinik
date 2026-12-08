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
        var hizmetler = await db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        var saatler = await db.CalismaSaatleri.ToListAsync();
        return View(new AnaSayfaViewModel(hizmetler, saatler.OrderBy(c => c.HaftaSirasi).ToList()));
    }

    public async Task<IActionResult> Iletisim()
    {
        var saatler = await db.CalismaSaatleri.ToListAsync();
        return View(saatler.OrderBy(c => c.HaftaSirasi).ToList());
    }

    public IActionResult Hakkimizda()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
