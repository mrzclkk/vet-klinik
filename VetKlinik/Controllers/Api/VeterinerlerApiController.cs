using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerApiController(ApplicationDbContext db, IRandevuService randevuService) : ControllerBase
{
    // GET /api/veterinerler
    [HttpGet]
    [ProducesResponseType<List<VeterinerDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<VeterinerDto>>> Listele()
    {
        // Entity yerine yalnızca gereken alanlar döner (DTO)
        return await db.Veterinerler
            .OrderBy(v => v.AdSoyad)
            .Select(v => new VeterinerDto(
                v.Id,
                v.AdSoyad,
                v.Uzmanliklar.OrderBy(u => u.Ad).Select(u => u.Ad).ToList(),
                v.Hizmetler.OrderBy(h => h.Ad).Select(h => new HizmetOzetDto(h.Id, h.Ad)).ToList()))
            .ToListAsync();
    }

    // GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-14
    [HttpGet("uygun")]
    [Authorize]
    [ProducesResponseType<List<UygunSaatDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<UygunSaatDto>>> Uygun(
        [FromQuery, Required(ErrorMessage = "hizmetId zorunludur.")] int? hizmetId,
        [FromQuery, Required(ErrorMessage = "tarih zorunludur (yyyy-AA-gg).")] DateOnly? tarih)
    {
        // Eksik veya bozuk parametrede [ApiController] kendiliğinden 400 döner
        if (tarih!.Value < DateOnly.FromDateTime(DateTime.Today))
            return Problem("Geçmiş bir tarih için uygun saat sorulamaz.", statusCode: StatusCodes.Status400BadRequest);

        if (!await db.Hizmetler.AnyAsync(h => h.Id == hizmetId))
            return Problem("Hizmet bulunamadı.", statusCode: StatusCodes.Status404NotFound);

        return await randevuService.UygunSaatleriGetirAsync(hizmetId!.Value, tarih.Value);
    }
}

public record HizmetOzetDto(int Id, string Ad);

public record VeterinerDto(int Id, string AdSoyad, List<string> Uzmanliklar, List<HizmetOzetDto> Hizmetler);
