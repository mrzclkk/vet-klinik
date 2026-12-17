using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class AsiKaydi : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Evcil hayvan")]
    [Required(ErrorMessage = "Evcil hayvan seçin.")]
    [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçin.")]
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Display(Name = "Aşı adı")]
    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
    public string AsiAdi { get; set; } = "";

    [Display(Name = "Aşı tarihi")]
    [DataType(DataType.Date)]
    [Required(ErrorMessage = "Aşı tarihi zorunludur.")]
    public DateOnly YapildigiTarih { get; set; }

    [Display(Name = "Sonraki doz tarihi")]
    [DataType(DataType.Date)]
    public DateOnly? SonrakiDozTarihi { get; set; }

    // Hâlâ beklenen dozlar, en yakından uzağa.
    // Aynı aşı hayvana sonradan yeniden yapıldıysa eski kaydın dozu artık beklenmez.
    public static List<AsiKaydi> BekleyenDozlar(IEnumerable<AsiKaydi> kayitlar) =>
        kayitlar
            .GroupBy(a => new { a.EvcilHayvanId, a.AsiAdi })
            .Select(g => g.MaxBy(a => a.YapildigiTarih)!)
            .Where(a => a.SonrakiDozTarihi is not null)
            .OrderBy(a => a.SonrakiDozTarihi)
            .ThenBy(a => a.AsiAdi)
            .ToList();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (YapildigiTarih == default)
        {
            yield return new ValidationResult(
                "Aşı tarihi zorunludur.", [nameof(YapildigiTarih)]);
        }
        else if (YapildigiTarih > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult(
                "Aşı tarihi gelecekte olamaz.", [nameof(YapildigiTarih)]);
        }

        if (SonrakiDozTarihi is DateOnly sonrakiDoz && sonrakiDoz <= YapildigiTarih)
        {
            yield return new ValidationResult(
                "Sonraki doz tarihi, aşı tarihinden sonra olmalıdır.",
                [nameof(SonrakiDozTarihi)]);
        }
    }
}
