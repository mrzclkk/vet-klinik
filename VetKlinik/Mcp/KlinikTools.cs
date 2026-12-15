using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

// Klinik bilgisini okuyan araçlar; randevu kuralları yine IRandevuService'tedir
[McpServerToolType]
public sealed class KlinikTools(ApplicationDbContext db, IRandevuService randevuService)
{
    [McpServerTool(Name = "hizmetleri_listele", ReadOnly = true)]
    [Description("Kliniğin sunduğu hizmetleri süre ve ücretleriyle listeler. Diğer araçlarda kullanılacak hizmetId buradan öğrenilir.")]
    public async Task<List<HizmetMcpDto>> HizmetleriListele(CancellationToken cancellationToken)
    {
        return await db.Hizmetler
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetMcpDto(h.Id, h.Ad, h.SureDakika, h.Ucret))
            .ToListAsync(cancellationToken);
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Seçilen hizmet ve tarih için hekimlerin randevuya uygun başlangıç saatlerini döndürür. Hizmet kimliği için hizmetleri_listele aracını kullanın.")]
    public async Task<List<UygunSaatDto>> UygunSaatler(
        [Description("Hizmetin kimliği.")]
        int hizmetId,
        [Description("Randevu tarihi; yyyy-AA-gg biçiminde (örnek: 2026-12-17).")]
        DateOnly tarih,
        CancellationToken cancellationToken)
    {
        // API ile aynı kontroller: geçmiş tarih ve olmayan hizmet açıklayıcı hata verir
        if (tarih < DateOnly.FromDateTime(DateTime.Today))
            throw new McpException("Geçmiş bir tarih için uygun saat sorulamaz.");

        if (!await db.Hizmetler.AnyAsync(h => h.Id == hizmetId, cancellationToken))
            throw new McpException("Hizmet bulunamadı. Geçerli kimlikler için hizmetleri_listele aracını kullanın.");

        return await randevuService.UygunSaatleriGetirAsync(hizmetId, tarih);
    }
}

public sealed record HizmetMcpDto(int Id, string Ad, int SureDakika, decimal Ucret);
