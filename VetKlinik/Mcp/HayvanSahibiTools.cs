using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

[McpServerToolType]
public sealed class HayvanSahibiTools(
    ApplicationDbContext db,
    IRandevuService randevuService,
    IHttpContextAccessor httpContextAccessor)
{
    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Kullanıcının kendi evcil hayvanının geçmiş ve yaklaşan aşılarını getirir.")]
    public async Task<AsiTakvimiDto> AsiTakvimi(
        [Description("Kayıtlı evcil hayvanın adı. Aynı adlı birden fazla hayvan varsa ad benzersiz olmalıdır.")]
        string hayvanAdi,
        CancellationToken cancellationToken)
    {
        var kullaniciId = KullaniciIdGetir();
        var hayvan = await HayvaniniBulAsync(hayvanAdi, kullaniciId, cancellationToken);
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        var gecmisAsilar = await db.AsiKayitlari
            .AsNoTracking()
            .Where(a => a.EvcilHayvanId == hayvan.Id && a.YapildigiTarih <= bugun)
            .OrderByDescending(a => a.YapildigiTarih)
            .ThenBy(a => a.AsiAdi)
            .Select(a => new AsiKaydiDto(a.AsiAdi, a.YapildigiTarih))
            .ToListAsync(cancellationToken);

        var yaklasanAsilar = await db.AsiKayitlari
            .AsNoTracking()
            .Where(a => a.EvcilHayvanId == hayvan.Id
                && a.SonrakiDozTarihi.HasValue
                && a.SonrakiDozTarihi.Value >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .ThenBy(a => a.AsiAdi)
            .Select(a => new AsiKaydiDto(a.AsiAdi, a.SonrakiDozTarihi!.Value))
            .ToListAsync(cancellationToken);

        return new AsiTakvimiDto(hayvan.Id, hayvan.Ad, gecmisAsilar, yaklasanAsilar);
    }

    [McpServerTool(Name = "randevu_olustur", Destructive = false)]
    [Description("Kullanıcının kendi evcil hayvanı için randevu oluşturur. Randevu Bekliyor durumunda açılır.")]
    public async Task<RandevuOlusturMcpCevabi> RandevuOlustur(
        [Description("Randevu alınacak, kullanıcının kendi kayıtlı evcil hayvanının adı.")]
        string hayvanAdi,
        [Description("İstenen hizmetin kimliği.")]
        int hizmetId,
        [Description("İstenen veterinerin kimliği.")]
        int veterinerId,
        [Description("Randevunun yerel tarih ve saati; ISO 8601 biçiminde.")]
        DateTime tarihSaat,
        CancellationToken cancellationToken)
    {
        if (hizmetId <= 0 || veterinerId <= 0)
            throw new McpException("Hizmet ve veteriner kimlikleri pozitif olmalıdır.");

        var kullaniciId = KullaniciIdGetir();
        var hayvan = await HayvaniniBulAsync(hayvanAdi, kullaniciId, cancellationToken);
        var sonuc = await randevuService.OlusturAsync(
            hayvan.Id, veterinerId, hizmetId, tarihSaat, kullaniciId);

        return sonuc.Basarili && sonuc.RandevuId is int randevuId
            ? new RandevuOlusturMcpCevabi(true, "Randevu talebiniz oluşturuldu.", randevuId)
            : new RandevuOlusturMcpCevabi(false, sonuc.Hata ?? "Randevu oluşturulamadı.", null);
    }

    private string KullaniciIdGetir()
    {
        var kullaniciId = httpContextAccessor.HttpContext?.User
            .FindFirstValue(ClaimTypes.NameIdentifier);
        return !string.IsNullOrWhiteSpace(kullaniciId)
            ? kullaniciId
            : throw new McpException("Kimliği doğrulanmış kullanıcı bulunamadı.");
    }

    internal async Task<(int Id, string Ad)> HayvaniniBulAsync(
        string hayvanAdi, string kullaniciId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(hayvanAdi) || hayvanAdi.Trim().Length > 50)
            throw new McpException("Hayvan adı boş olamaz ve en fazla 50 karakter olabilir.");

        var eslesenHayvanlar = await db.EvcilHayvanlar
            .AsNoTracking()
            .Where(h => h.SahipId == kullaniciId)
            .Select(h => new { h.Id, h.Ad })
            .ToListAsync(cancellationToken);

        var eslesenler = eslesenHayvanlar
            .Where(h => AdlarAyniMi(h.Ad, hayvanAdi.Trim()))
            .ToList();

        return eslesenler.Count switch
        {
            1 => (eslesenler[0].Id, eslesenler[0].Ad),
            0 => throw new McpException("Bu adla kayıtlı kendi evcil hayvanınız bulunamadı."),
            _ => throw new McpException("Aynı adda birden fazla evcil hayvanınız var; randevu için adını benzersizleştirin.")
        };
    }

    // Büyük/küçük harf farkı önemsizdir. Türkçe kuralla "ışık" = "Işık" olur;
    // ikinci karşılaştırma "LIMON" gibi Türkçe karaktersiz yazımları da kabul eder.
    private static bool AdlarAyniMi(string kayitliAd, string arananAd) =>
        string.Compare(kayitliAd, arananAd, CultureInfo.GetCultureInfo("tr-TR"), CompareOptions.IgnoreCase) == 0
        || string.Equals(kayitliAd, arananAd, StringComparison.OrdinalIgnoreCase);
}

public sealed record RandevuOlusturMcpCevabi(bool Basarili, string Mesaj, int? RandevuId);
