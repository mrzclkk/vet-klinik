using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// "Randevu al" ve "Randevuyu düzenle" formlarının ortak gün seçimi
public class RandevuTakvimi
{
    public List<CalismaSaati> CalismaSaatleri { get; set; } = [];

    // Form hangi günle açılsın; boşsa veya o gün seçilemiyorsa ilk uygun gün
    public DateTime? SeciliGun { get; set; }

    // Klinik o gün kapalıysa veya bugün kapanış saati geçtiyse gün formda seçilemez
    public bool GunSecilebilir(DateTime gun) =>
        CalismaSaatleri.Any(c => c.Gun == gun.DayOfWeek && gun.Date + c.Kapanis.ToTimeSpan() > DateTime.Now);
}

public class RandevuOlusturViewModel : RandevuTakvimi
{
    public List<EvcilHayvan> Hayvanlar { get; set; } = [];
    public List<Hizmet> Hizmetler { get; set; } = [];

    // Hizmet veya hayvan sayfasından gelindiğinde form bu seçimlerle açılır
    public int? SeciliHizmetId { get; set; }
    public int? SeciliHayvanId { get; set; }
}

public class RandevuDuzenleViewModel : RandevuTakvimi
{
    public int Id { get; set; }
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = "";
    public string HayvanAdi { get; set; } = "";
    public int MevcutVeterinerId { get; set; }
    public string MevcutVeterinerAdi { get; set; } = "";
    public DateTime MevcutBaslangic { get; set; }

    [Display(Name = "Veteriner")]
    [Required(ErrorMessage = "Veteriner seçin.")]
    public int? VeterinerId { get; set; }

    [Display(Name = "Başlangıç saati")]
    [Required(ErrorMessage = "Uygun bir saat seçin.")]
    public DateTime? Baslangic { get; set; }
}

public class MuayeneNotuFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Muayene notu")]
    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    public string MuayeneNotu { get; set; } = "";
}
