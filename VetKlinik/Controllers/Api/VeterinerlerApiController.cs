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
