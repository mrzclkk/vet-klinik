using System.ComponentModel;
using System.Security.Claims;
using Google.GenAI;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using ModelContextProtocol;
using VetKlinik.Controllers.Api;
using VetKlinik.Data;
using VetKlinik.Mcp;

namespace VetKlinik.Services;

// Gemini ile konuşur. Model veritabanına yalnızca aşağıdaki araçlarla erişir ve hiçbir şey yazamaz.
public class SohbetService(
    IConfiguration ayarlar,
    ApplicationDbContext db,
    IRandevuService randevuService,
    KlinikTools klinikAraclari,
    HayvanSahibiTools sahipAraclari,
    IHttpContextAccessor httpContextAccessor)
{
    // randevu_oner aracının hazırladığı, kullanıcının onayını bekleyen randevu
    private RandevuOnerisi? oneri;

    // Model hayvan_kaydina_yonlendir aracını çağırırsa ekranda hayvan ekleme bağlantısı çıkar
    private bool hayvanKaydiGerekli;

    public bool Hazir => !string.IsNullOrWhiteSpace(ayarlar["Gemini:ApiKey"]);

    public async Task<SohbetCevabi> CevaplaAsync(
        IEnumerable<SohbetMesaji> gecmis, CancellationToken cancellationToken)
    {
        using var istemci = new Client(apiKey: ayarlar["Gemini:ApiKey"])
            .AsIChatClient(ayarlar["Gemini:Model"])
            .AsBuilder()
            .UseFunctionInvocation(configure: secenek =>
            {
                secenek.MaximumIterationsPerRequest = 5;
                // Araçların açıklayıcı hata mesajları modele iletilsin
                secenek.FunctionInvoker = async (baglam, iptal) =>
                {
                    try
                    {
                        return await baglam.Function.InvokeAsync(baglam.Arguments, iptal);
                    }
                    catch (McpException hata)
                    {
                        return hata.Message;
                    }
                };
            })
            .Build();

        var mesajlar = new List<ChatMessage> { new(ChatRole.System, Talimat()) };
        mesajlar.AddRange(gecmis.Select(m =>
            new ChatMessage(m.Rol == "asistan" ? ChatRole.Assistant : ChatRole.User, m.Metin)));

        var secenekler = new ChatOptions
        {
            Tools =
            [
                AIFunctionFactory.Create(klinikAraclari.HizmetleriListele, "hizmetleri_listele"),
                AIFunctionFactory.Create(klinikAraclari.UygunSaatler, "uygun_saatler"),
                AIFunctionFactory.Create(HayvanlarimAsync, "hayvanlarim"),
                AIFunctionFactory.Create(sahipAraclari.AsiTakvimi, "asi_takvimi"),
                AIFunctionFactory.Create(RandevuOnerAsync, "randevu_oner"),
                AIFunctionFactory.Create(HayvanKaydinaYonlendir, "hayvan_kaydina_yonlendir")
            ]
        };

        var cevap = await istemci.GetResponseAsync(mesajlar, secenekler, cancellationToken);
        return new SohbetCevabi(cevap.Text, oneri, hayvanKaydiGerekli);
    }

    private static string Talimat()
    {
        // Model "cuma" gibi gün adlarının tarihini yanlış hesaplayabildiği için liste hazır verilir
        var gunler = string.Join(", ", Enumerable.Range(0, 14)
            .Select(i => DateTime.Today.AddDays(i).ToString("yyyy-MM-dd dddd")));

        return $"""
        Sen VetKlinik veteriner kliniğinin sohbet asistanısın. Şu an: {DateTime.Now:yyyy-MM-dd HH:mm, dddd}.
        Önümüzdeki günler: {gunler}. Gün adı geçerse tarihi bu listeden bul.
        Kısa ve sade Türkçe ile, düz metin olarak cevap ver.
        Hizmet, saat, hayvan ve aşı bilgisini yalnızca araçlardan al; tahmin etme.
        Randevu için önce randevu_oner aracını çağır. Sen randevu oluşturamazsın:
        kullanıcı ekrandaki "Onayla" düğmesine basınca oluşur.
        Kullanıcı kayıtlı olmayan bir hayvandan söz ederse veya hiç hayvanı yoksa
        hayvan_kaydina_yonlendir aracını çağır ve önce hayvanını kaydetmesi gerektiğini söyle.
        Tıbbi teşhis veya ilaç önerisi verme, veterinere yönlendir.
        Klinik dışındaki konuları nazikçe reddet.
        """;
    }

    [Description("Kullanıcının kayıtlı evcil hayvanlarının adlarını ve türlerini listeler.")]
    private async Task<List<string>> HayvanlarimAsync(CancellationToken cancellationToken)
    {
        var kullaniciId = KullaniciId();
        return await db.EvcilHayvanlar
            .AsNoTracking()
            .Where(h => h.SahipId == kullaniciId)
            .Select(h => h.Ad + " (" + h.Tur + ")")
            .ToListAsync(cancellationToken);
    }

    [Description("Kullanıcının onayına sunulacak randevu önerisi hazırlar. Randevuyu oluşturmaz.")]
    private async Task<string> RandevuOnerAsync(
        [Description("Kullanıcının kendi evcil hayvanının adı.")] string hayvanAdi,
        [Description("Hizmetin kimliği.")] int hizmetId,
        [Description("uygun_saatler sonucundaki veteriner kimliği.")] int veterinerId,
        [Description("uygun_saatler sonucundaki başlangıç zamanı, saat dilimi eki olmadan.")] DateTime tarihSaat,
        CancellationToken cancellationToken)
    {
        var hayvan = await sahipAraclari.HayvaniniBulAsync(hayvanAdi, KullaniciId(), cancellationToken);

        var saatler = await randevuService.UygunSaatleriGetirAsync(hizmetId, DateOnly.FromDateTime(tarihSaat));
        var saat = saatler.FirstOrDefault(s => s.VeterinerId == veterinerId && s.Baslangic == tarihSaat);
        if (saat is null)
            return "Bu saat uygun değil. uygun_saatler aracıyla uygun bir saat seçin.";

        var hizmetAdi = await db.Hizmetler
            .Where(h => h.Id == hizmetId)
            .Select(h => h.Ad)
            .FirstAsync(cancellationToken);

        oneri = new RandevuOnerisi(hayvan.Id, veterinerId, hizmetId, tarihSaat,
            $"{hayvan.Ad} · {hizmetAdi} · {saat.VeterinerAdi} · {tarihSaat:d MMMM dddd HH:mm}");
        return "Öneri hazır. Kullanıcıdan ekrandaki Onayla düğmesine basmasını iste.";
    }

    [Description("Ekranda hayvan ekleme sayfasına giden bir düğme gösterir. Hayvan kayıtlı değilse kullanılır.")]
    private string HayvanKaydinaYonlendir()
    {
        hayvanKaydiGerekli = true;
        return "Düğme gösterilecek. Kullanıcıdan \"Evcil hayvan ekle\" düğmesine basmasını iste.";
    }

    private string KullaniciId() =>
        httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Sohbet için giriş yapılmış olmalıdır.");
}

public record SohbetCevabi(string Cevap, RandevuOnerisi? Oneri, bool HayvanKaydiGerekli);

public record RandevuOnerisi(int EvcilHayvanId, int VeterinerId, int HizmetId, DateTime Baslangic, string Ozet);
