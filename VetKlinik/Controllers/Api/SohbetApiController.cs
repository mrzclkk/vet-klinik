using System.ComponentModel.DataAnnotations;
using Google.GenAI;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/sohbet")]
[Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
public class SohbetApiController(SohbetService sohbetService, ILogger<SohbetApiController> gunluk) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<SohbetCevabi>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<SohbetCevabi>> Sor(SohbetIstegi istek, CancellationToken cancellationToken)
    {
        if (!sohbetService.Hazir)
            return Problem("Sohbet asistanı yapılandırılmadı (Gemini API anahtarı yok).",
                statusCode: StatusCodes.Status503ServiceUnavailable);

        // Gemini cevap vermezse kullanıcı süresiz beklemesin
        using var sure = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        sure.CancelAfter(TimeSpan.FromSeconds(45));

        try
        {
            return await sohbetService.CevaplaAsync(istek.Mesajlar, sure.Token);
        }
        catch (ClientError hata) when (hata.StatusCode == StatusCodes.Status429TooManyRequests)
        {
            gunluk.LogWarning("Gemini istek sınırı doldu: {Mesaj}", hata.Message);
            return Problem("Asistanın istek sınırı doldu. Bir dakika sonra tekrar deneyin.",
                statusCode: StatusCodes.Status429TooManyRequests);
        }
        catch (Exception hata) when (!cancellationToken.IsCancellationRequested)
        {
            // Geçersiz anahtar, bağlantı sorunu veya zaman aşımı
            gunluk.LogError(hata, "Gemini isteği başarısız oldu.");
            return Problem("Asistana şu an ulaşılamıyor. Biraz sonra tekrar deneyin.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }
}

public class SohbetIstegi
{
    [Required, MinLength(1), MaxLength(20, ErrorMessage = "En fazla 20 mesaj gönderilebilir.")]
    public List<SohbetMesaji> Mesajlar { get; init; } = [];
}

public class SohbetMesaji
{
    [Required, RegularExpression("kullanici|asistan")]
    public string Rol { get; init; } = "";

    [Required(ErrorMessage = "Mesaj boş olamaz."), StringLength(4000, ErrorMessage = "Mesaj çok uzun.")]
    public string Metin { get; init; } = "";
}
