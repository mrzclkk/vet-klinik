using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

// Yönetim asistanının araçları: tüm kliniğin verisini okur, hiçbir şey değiştirmez.
// SohbetService bunları modele yalnızca Admin rolündeki kullanıcı için verir.
// Üyelerin e-postası ve muayene notları bilerek döndürülmez; sonuçlar Gemini'ye gider.
public class YonetimAraclari(ApplicationDbContext db)
{
    private const int EnFazlaSatir = 50;

    // Kayıtlar ekrana modelin yazdığı metinden değil buradan basılır;
    // model uzun listeyi aktarırken saatleri karıştırabiliyor
    public List<SohbetListesi> Listeler { get; } = [];

    [Description("Klinikteki randevuları ekranda listeler; geçerli randevu sayısını (iptal ve ret hariç), duruma göre sayıları ve tamamlananlardan ciroyu döner.")]
    public async Task<RandevuListesiDto> RandevulariListeleAsync(
        [Description("İlk gün, yyyy-AA-gg. Tarih sınırı yoksa boş bırakın.")] DateOnly? ilkGun = null,
        [Description("Son gün (dahil), yyyy-AA-gg. Tek gün için ilkGun ile aynı. Tarih sınırı yoksa boş bırakın.")] DateOnly? sonGun = null,
        [Description("Yalnızca bu durumdaki randevular. Hepsi için boş bırakın.")] RandevuDurumu? durum = null,
        CancellationToken cancellationToken = default)
    {
        var sorgu = db.Randevular.AsNoTracking();
        if (ilkGun is DateOnly ilk)
        {
            var baslangic = ilk.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.Baslangic >= baslangic);
        }
        if (sonGun is DateOnly son)
        {
            var bitis = son.AddDays(1).ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.Baslangic < bitis);
        }
        if (durum is not null)
            sorgu = sorgu.Where(r => r.Durum == durum);

        var randevular = await sorgu
            .OrderBy(r => r.Baslangic)
            .Select(r => new
            {
                r.Baslangic,
                Hayvan = r.EvcilHayvan!.Ad,
                r.EvcilHayvan.Tur,
                Sahip = r.EvcilHayvan.Sahip!.AdSoyad,
                Hizmet = r.Hizmet!.Ad,
                Veteriner = r.Veteriner!.AdSoyad,
                r.Durum,
                r.Ucret
            })
            .ToListAsync(cancellationToken);

        var satirlar = ListeEkle(
            (durum is RandevuDurumu d ? $"Randevular ({DurumAdi(d)})" : "Randevular") + AralikMetni(ilkGun, sonGun),
            randevular.Select(r =>
                $"{r.Baslangic:d MMMM dddd HH:mm} · {r.Hayvan} ({r.Tur}, {r.Sahip}) · {r.Hizmet} · {r.Veteriner} · {DurumAdi(r.Durum)}"));

        // Yönetim panelindeki gibi, iptal edilen ve reddedilenler geçerli sayılmaz
        return new RandevuListesiDto(
            randevular.Count(r => r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.Iptal),
            randevular.GroupBy(r => r.Durum).ToDictionary(g => DurumAdi(g.Key), g => g.Count()),
            randevular.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret),
            satirlar);
    }

    [Description("Klinikteki aşıları ekranda listeler ve sayısını döner.")]
    public async Task<AsiListesiDto> AsilariListeleAsync(
        [Description("Yapilan: o günlerde yapılan aşılar. DozuGelen: sonraki dozu o günlere denk gelenler. Geciken: bugün itibarıyla dozu geçmiş olanlar; tarih gerekmez.")]
        AsiListeTuru tur,
        [Description("İlk gün, yyyy-AA-gg.")] DateOnly? ilkGun = null,
        [Description("Son gün (dahil), yyyy-AA-gg. Tek gün için ilkGun ile aynı.")] DateOnly? sonGun = null,
        CancellationToken cancellationToken = default)
    {
        var sorgu = db.AsiKayitlari.AsNoTracking();
        var sonrakiDoz = tur != AsiListeTuru.Yapilan;

        // Aynı aşı hayvana sonradan yeniden yapıldıysa eski kaydın dozu artık beklenmez
        if (sonrakiDoz)
            sorgu = sorgu.Where(a => a.SonrakiDozTarihi != null
                && !db.AsiKayitlari.Any(y => y.EvcilHayvanId == a.EvcilHayvanId
                    && y.AsiAdi == a.AsiAdi
                    && y.YapildigiTarih > a.YapildigiTarih));

        if (tur == AsiListeTuru.Geciken)
        {
            ilkGun = null;
            sonGun = null;
            var bugun = DateOnly.FromDateTime(DateTime.Today);
            sorgu = sorgu.Where(a => a.SonrakiDozTarihi < bugun);
        }

        if (ilkGun is not null)
            sorgu = sorgu.Where(a => (sonrakiDoz ? a.SonrakiDozTarihi : a.YapildigiTarih) >= ilkGun);
        if (sonGun is not null)
            sorgu = sorgu.Where(a => (sonrakiDoz ? a.SonrakiDozTarihi : a.YapildigiTarih) <= sonGun);

        var asilar = await sorgu
            .Select(a => new
            {
                Tarih = sonrakiDoz ? a.SonrakiDozTarihi!.Value : a.YapildigiTarih,
                a.AsiAdi,
                Hayvan = a.EvcilHayvan!.Ad,
                a.EvcilHayvan.Tur,
                Sahip = a.EvcilHayvan.Sahip!.AdSoyad
            })
            .OrderBy(a => a.Tarih)
            .ToListAsync(cancellationToken);

        var baslik = tur switch
        {
            AsiListeTuru.Yapilan => "Yapılan aşılar",
            AsiListeTuru.DozuGelen => "Dozu gelen aşılar",
            _ => "Geciken aşılar"
        };
        var satirlar = ListeEkle(baslik + AralikMetni(ilkGun, sonGun),
            asilar.Select(a => $"{a.Tarih:d MMMM yyyy dddd} · {a.AsiAdi} · {a.Hayvan} ({a.Tur}, {a.Sahip})"));

        return new AsiListesiDto(asilar.Count, satirlar);
    }

    // Listeyi ekranda gösterilecekler arasına koyar; modele de aynı satırlar döner
    private List<string> ListeEkle(string baslik, IEnumerable<string> kayitlar)
    {
        var tumu = kayitlar.ToList();
        var satirlar = tumu.Take(EnFazlaSatir).ToList();
        if (tumu.Count > EnFazlaSatir)
            satirlar.Add($"… ve {tumu.Count - EnFazlaSatir} kayıt daha");

        if (satirlar.Count > 0 && Listeler.All(l => l.Baslik != baslik))
            Listeler.Add(new SohbetListesi(baslik, satirlar));
        return satirlar;
    }

    // Kullanıcı botun hangi günlere baktığını başlıkta görür
    private static string AralikMetni(DateOnly? ilk, DateOnly? son) => (ilk, son) switch
    {
        (null, null) => "",
        (DateOnly i, DateOnly s) when i == s => $" · {i:d MMMM yyyy}",
        (DateOnly i, DateOnly s) => $" · {i:d MMMM} – {s:d MMMM yyyy}",
        (DateOnly i, null) => $" · {i:d MMMM yyyy} ve sonrası",
        (null, DateOnly s) => $" · {s:d MMMM yyyy} ve öncesi"
    };

    private static string DurumAdi(RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "Onay bekliyor",
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        _ => "İptal edildi"
    };
}

public enum AsiListeTuru { Yapilan, DozuGelen, Geciken }

public record SohbetListesi(string Baslik, List<string> Satirlar);

public record RandevuListesiDto(
    int GecerliRandevuSayisi, Dictionary<string, int> DurumaGoreSayi, decimal TamamlananCiro, List<string> Randevular);

public record AsiListesiDto(int Toplam, List<string> Asilar);
