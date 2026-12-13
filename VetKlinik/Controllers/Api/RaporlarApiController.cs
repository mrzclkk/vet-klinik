using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/raporlar")]
[Authorize(Roles = Roller.Admin)]
public class RaporlarApiController(ApplicationDbContext db) : ControllerBase
{
    // GET /api/raporlar/hizmet-ozeti
    // Hizmet başına randevu sayısı (reddedilen ve iptal edilenler hariç) ve tamamlanan randevulardan ciro
    [HttpGet("hizmet-ozeti")]
    [ProducesResponseType<List<HizmetOzetiDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<HizmetOzetiDto>>> HizmetOzeti()
    {
        // SQLite decimal toplamayı sunucuda yapamaz; satırlar çekilip bellekte gruplanır
        var satirlar = await db.Randevular
            .Where(r => r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.Iptal)
            .Select(r => new { r.HizmetId, HizmetAdi = r.Hizmet!.Ad, r.Durum, r.Ucret })
            .ToListAsync();

        return satirlar
            .GroupBy(r => new { r.HizmetId, r.HizmetAdi })
            .Select(g => new HizmetOzetiDto(
                g.Key.HizmetId,
                g.Key.HizmetAdi,
                g.Count(),
                g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                g.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret)))
            .OrderByDescending(o => o.Ciro)
            .ThenBy(o => o.HizmetAdi)
            .ToList();
    }
}

public record HizmetOzetiDto(int HizmetId, string HizmetAdi, int RandevuSayisi, int TamamlananSayisi, decimal Ciro);
