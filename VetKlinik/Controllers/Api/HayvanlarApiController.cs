using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/hayvanlar")]
public class HayvanlarApiController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet("{id:int}/asilar")]
    [Authorize]
    [ProducesResponseType<AsiTakvimiDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
    {
        var hayvanSorgusu = db.EvcilHayvanlar
            .AsNoTracking()
            .Where(h => h.Id == id);

        if (!User.IsInRole(Roller.Admin) && !User.IsInRole(Roller.Veteriner))
        {
            var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            hayvanSorgusu = hayvanSorgusu.Where(h => h.SahipId == kullaniciId);
        }

        var hayvan = await hayvanSorgusu
            .Select(h => new { h.Id, h.Ad })
            .FirstOrDefaultAsync();
        if (hayvan is null)
            return Problem("Evcil hayvan bulunamadı.", statusCode: StatusCodes.Status404NotFound);

        var kayitlar = await db.AsiKayitlari
            .AsNoTracking()
            .Where(a => a.EvcilHayvanId == id)
            .ToListAsync();

        return AsiTakvimiDto.Olustur(hayvan.Id, hayvan.Ad, kayitlar);
    }
}
