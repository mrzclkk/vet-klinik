using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using ModelContextProtocol;
using VetKlinik.Controllers.Api;
using VetKlinik.Data;
using VetKlinik.Mcp;
using VetKlinik.Models;

namespace VetKlinik.Services;

// Gemini ile konuşur. Model veritabanına yalnızca aşağıdaki araçlarla erişir ve hiçbir şey yazamaz.
public class SohbetService(
    IConfiguration ayarlar,
    ApplicationDbContext db,
    IRandevuService randevuService,
    KlinikTools klinikAraclari,
    HayvanSahibiTools sahipAraclari,
    YonetimAraclari yonetimAraclari,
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
        // Admin yönetim asistanını, üye kendi asistanını kullanır; araçları ve talimatları ayrıdır
        var yonetici = httpContextAccessor.HttpContext?.User.IsInRole(Roller.Admin) == true;

        // Gemini yoğunken 503 döner; birkaç saniye arayla en fazla iki kez daha denenir
        var baglantiAyari = new HttpOptions
        {
            RetryOptions = new HttpRetryOptions { Attempts = 3, HttpStatusCodes = [503] }
        };

        using var istemci = new Client(apiKey: ayarlar["Gemini:ApiKey"], httpOptions: baglantiAyari)
            .AsIChatClient(ayarlar["Gemini:Model"])
            .AsBuilder()
            .UseFunctionInvocation(configure: secenek =>
            {
                // Randevu önerisi dört araç adımı ister; kalanı modelin hatalı çağrıları için paydır.
                // Hak biterse model cevap yazamadan durur
                secenek.MaximumIterationsPerRequest = 8;
                // Araçların açıklayıcı hata mesajları modele iletilsin
                secenek.FunctionInvoker = async (baglam, iptal) =>
                {
                    try
                    {
                        var sonuc = await baglam.Function.InvokeAsync(baglam.Arguments, iptal);
                        // Model boş listeyi ("[]") bazen "uygun saat var" diye okuyor; sonuç yazıyla söylenir
                        return sonuc is JsonElement { ValueKind: JsonValueKind.Array } liste && liste.GetArrayLength() == 0
                            ? "Sonuç yok: istenen ölçütlerde uygun saat veya kayıt bulunmuyor."
                            : sonuc;
                    }
                    catch (McpException hata)
                    {
                        return hata.Message;
                    }
                };
            })
            .Build();

        var mesajlar = new List<ChatMessage> { new(ChatRole.System, yonetici ? YonetimTalimati(gecmis) : UyeTalimati()) };
        mesajlar.AddRange(gecmis.Select(m =>
            new ChatMessage(m.Rol == "asistan" ? ChatRole.Assistant : ChatRole.User, m.Metin)));

        var secenekler = new ChatOptions
        {
            Temperature = 0,
            Tools =
            [
                AIFunctionFactory.Create(klinikAraclari.HizmetleriListele, "hizmetleri_listele"),
                AIFunctionFactory.Create(klinikAraclari.UygunSaatler, "uygun_saatler"),
                .. yonetici ? YonetimAracListesi() : UyeAracListesi()
            ]
        };

        var cevap = await istemci.GetResponseAsync(mesajlar, secenekler, cancellationToken);
        return new SohbetCevabi(cevap.Text, oneri, hayvanKaydiGerekli, yonetimAraclari.Listeler);
    }

    private List<AITool> UyeAracListesi() =>
    [
        AIFunctionFactory.Create(HayvanlarimAsync, "hayvanlarim"),
        AIFunctionFactory.Create(sahipAraclari.AsiTakvimi, "asi_takvimi"),
        AIFunctionFactory.Create(RandevuOnerAsync, "randevu_oner"),
        AIFunctionFactory.Create(HayvanKaydinaYonlendir, "hayvan_kaydina_yonlendir")
    ];

    private List<AITool> YonetimAracListesi() =>
    [
        AIFunctionFactory.Create(yonetimAraclari.RandevulariListeleAsync, "randevulari_listele"),
        AIFunctionFactory.Create(yonetimAraclari.AsilariListeleAsync, "asilari_listele")
    ];

    private static string YonetimTalimati(IEnumerable<SohbetMesaji> gecmis)
    {
        // Hafta ve ay sınırları hazır verilir; model tarih hesabında yanılabiliyor
        var bugun = DateTime.Today;
        var pazartesi = bugun.AddDays(-(((int)bugun.DayOfWeek + 6) % 7));
        var ayBasi = new DateTime(bugun.Year, bugun.Month, 1);
        // Hafta konuşulmadıysa gün adları önümüzdeki yedi günü anlatır
        var gunler = KonusulanHafta(gecmis) is int hafta ? pazartesi.AddDays(7 * hafta) : bugun;
        string Aralik(DateTime ilk, DateTime son) => $"{ilk:yyyy-MM-dd} – {son:yyyy-MM-dd}";

        return $"""
        Senin adın VetAI. VetKlinik veteriner kliniğinin yönetim asistanısın; klinik yöneticisiyle konuşuyorsun.
        Şu an: {DateTime.Now:yyyy-MM-dd HH:mm, dddd}.
        Bu hafta: {Aralik(pazartesi, pazartesi.AddDays(6))}.
        Geçen hafta: {Aralik(pazartesi.AddDays(-7), pazartesi.AddDays(-1))}.
        Gelecek hafta: {Aralik(pazartesi.AddDays(7), pazartesi.AddDays(13))}.
        Bu ay: {Aralik(ayBasi, ayBasi.AddMonths(1).AddDays(-1))}.
        Yalnızca gün adı söylenirse ("peki cuma günü?") tarihi şudur: {GunListesi(gunler, 7)}.
        Tarihleri bu listelerden bul, kendin hesaplama.
        Özetin başında baktığın tarihi veya tarih aralığını yaz ("21–27 Aralık arasında" gibi).
        Kısa ve sade Türkçe ile, düz metin olarak cevap ver; yıldız, kalın yazı veya tablo kullanma.
        Araçların bulduğu kayıtlar cevabının altında liste olarak zaten gösterilir. Kayıtları tek tek yazma;
        sayıları içeren bir iki cümlelik özet yaz. Yalnızca tek bir kayıt sorulursa onun bilgisini yaz.
        Bilgiyi yalnızca araçlardan al, tahmin etme. Sayıları araçların verdiği toplamlardan söyle.
        Randevu sayısı olarak geçerli randevu sayısını söyle; iptal ve reddedilenleri ayrıca belirt.
        Yalnızca sorulanla ilgili aracı çağır. Genel durum veya özet istenirse randevuları,
        dozu gelen aşıları ve geciken aşıları ayrı ayrı listele.
        Sen kayıt değiştiremezsin; onay, ret ve düzenleme için ilgili yönetim sayfasına yönlendir.
        Klinik dışındaki konuları nazikçe reddet.
        """;
    }

    // Kullanıcının en son andığı hafta: -1 geçen, 0 bu, 1 gelecek hafta. Hafta anılmadıysa veya sonradan
    // bugün, yarın ya da ay sorulduysa null döner. Model bunu kendisi bulunca haftaları karıştırabiliyor
    private static int? KonusulanHafta(IEnumerable<SohbetMesaji> gecmis)
    {
        (string Ifade, int? Hafta)[] ifadeler =
        [
            ("geçen hafta", -1), ("bu hafta", 0), ("gelecek hafta", 1), ("önümüzdeki hafta", 1), ("haftaya", 1),
            ("bugün", null), ("yarın", null), ("yarin", null), ("bu ay", null)
        ];

        // Harf büyüklüğü ve Türkçe işaretler önemsenmez: "Gecen hafta" da bulunur.
        // ı ile i ayrı harf sayıldığından "yarin" ayrıca yazılır; "YARIN" da onunla bulunur
        bool Geciyor(string metin, string ifade) => CultureInfo.InvariantCulture.CompareInfo
            .IndexOf(metin, ifade, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

        return gecmis
            .Where(m => m.Rol != "asistan")
            .Reverse()
            .SelectMany(m => ifadeler.Where(i => Geciyor(m.Metin, i.Ifade)))
            .FirstOrDefault()
            .Hafta;
    }

    // Model "cuma" gibi gün adlarının tarihini yanlış hesaplayabildiği için liste hazır verilir
    private static string GunListesi(DateTime ilk, int adet) =>
        string.Join(", ", Enumerable.Range(0, adet).Select(i => ilk.AddDays(i).ToString("yyyy-MM-dd dddd")));

    private static string UyeTalimati()
    {
        return $"""
        Senin adın VetAI. VetKlinik veteriner kliniğinin sohbet asistanısın. Şu an: {DateTime.Now:yyyy-MM-dd HH:mm, dddd}.
        Önümüzdeki günler: {GunListesi(DateTime.Today, 14)}. Gün adı geçerse tarihi bu listeden bul.
        Kısa ve sade Türkçe ile, düz metin olarak cevap ver. Tarihleri "20 Aralık Pazar" biçiminde yaz.
        Hizmet, saat, hayvan ve aşı bilgisini yalnızca araçlardan al; tahmin etme.
        Aşı sorulursa önce geciken dozları tarihiyle söyle, sonra yaklaşanları.
        Randevu için önce randevu_oner aracını çağır. Sen randevu oluşturamazsın:
        kullanıcı ekrandaki "Onayla" düğmesine basınca oluşur.
        İstenen günde uygun saat yoksa başka günleri kendin deneme; bunu söyle ve hangi günü istediğini sor.
        Mevcut randevular sana kapalıdır; randevusu var veya yok deme. Kullanıcı randevusunu görmek,
        değiştirmek veya iptal etmek isterse menüdeki Randevularım sayfasına yönlendir: bekleyen randevuyu
        oradan kendisi düzenler veya iptal eder, onaylanmış randevu için kliniği araması gerekir.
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

public record SohbetCevabi(
    string Cevap, RandevuOnerisi? Oneri, bool HayvanKaydiGerekli, List<SohbetListesi> Listeler);

public record RandevuOnerisi(int EvcilHayvanId, int VeterinerId, int HizmetId, DateTime Baslangic, string Ozet);
