using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Uye)]
public class RandevularController(ApplicationDbContext db) : Controller
{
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
                .Select(h => new SelectListItem(h.Ad, h.Id.ToString()))
                .ToListAsync(),
            Hizmetler = await db.Hizmetler
                .AsNoTracking()
                .OrderBy(h => h.Ad)
                .Select(h => new SelectListItem(h.Ad, h.Id.ToString()))
                .ToListAsync()
        };

        // Listede olmayan (başkasının hayvanı, silinmiş hizmet) numaralar sessizce yok sayılır
        model.SeciliHizmetId = model.Hizmetler.Any(h => h.Value == hizmetId?.ToString()) ? hizmetId : null;
        model.SeciliHayvanId = model.Hayvanlar.Any(h => h.Value == evcilHayvanId?.ToString()) ? evcilHayvanId : null;

        return View(model);
    }
}
