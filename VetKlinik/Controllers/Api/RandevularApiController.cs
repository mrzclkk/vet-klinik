using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/randevular")]
[Authorize(Roles = Roller.Uye)]
public class RandevularApiController(IRandevuService randevuService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<RandevuOlusturCevabi>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<RandevuOlusturCevabi>> Olustur(RandevuOlusturIstegi istek)
    {
        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (kullaniciId is null)
            return Unauthorized();

        var sonuc = await randevuService.OlusturAsync(
            istek.EvcilHayvanId!.Value,
            istek.VeterinerId!.Value,
            istek.HizmetId!.Value,
            istek.Baslangic!.Value,
            kullaniciId);

        if (!sonuc.Basarili)
            return Problem(sonuc.Hata, statusCode: StatusCodes.Status400BadRequest);

        if (sonuc.RandevuId is not int randevuId)
            throw new InvalidOperationException("Başarılı randevu sonucu bir kayıt numarası içermelidir.");

        return StatusCode(StatusCodes.Status201Created, new RandevuOlusturCevabi(randevuId));
    }
}

public class RandevuOlusturIstegi
{
    [Required(ErrorMessage = "Evcil hayvan zorunludur.")]
    public int? EvcilHayvanId { get; init; }

    [Required(ErrorMessage = "Veteriner zorunludur.")]
    public int? VeterinerId { get; init; }

    [Required(ErrorMessage = "Hizmet zorunludur.")]
    public int? HizmetId { get; init; }

    [Required(ErrorMessage = "Başlangıç zamanı zorunludur.")]
    public DateTime? Baslangic { get; init; }
}

public record RandevuOlusturCevabi(int RandevuId);
