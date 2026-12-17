using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class EvcilHayvan : IValidatableObject
{
    // Yanlış yazılan değerleri yakalamak için üst sınırlar
    public const int EnFazlaKilo = 1000;
    public const int EnFazlaYas = 100;

    public int Id { get; set; }

    public string SahipId { get; set; } = "";
    public ApplicationUser? Sahip { get; set; }

    [Display(Name = "Hayvan adı")]
    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(50, ErrorMessage = "Hayvan adı en fazla 50 karakter olabilir.")]
    public string Ad { get; set; } = "";

    [Display(Name = "Tür")]
    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50, ErrorMessage = "Tür en fazla 50 karakter olabilir.")]
    public string Tur { get; set; } = "";

    [Display(Name = "Irk")]
    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(50, ErrorMessage = "Irk en fazla 50 karakter olabilir.")]
    public string Irk { get; set; } = "";

    [Display(Name = "Doğum tarihi")]
    [DataType(DataType.Date)]
    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    public DateOnly DogumTarihi { get; set; }

    [Display(Name = "Kilo (kg)")]
    [Required(ErrorMessage = "Kilo zorunludur.")]
    public decimal Kilo { get; set; }

    public string? FotografYolu { get; set; }

    public List<AsiKaydi> AsiKayitlari { get; set; } = [];
    public List<Randevu> Randevular { get; set; } = [];

    // "3 yaşında", bir yaşından küçükse "8 aylık"
    public string Yas()
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var ay = (bugun.Year - DogumTarihi.Year) * 12 + bugun.Month - DogumTarihi.Month;
        if (bugun.Day < DogumTarihi.Day)
            ay--;
        return ay >= 12 ? $"{ay / 12} yaşında" : ay > 0 ? $"{ay} aylık" : "Yeni doğan";
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DogumTarihi == default)
        {
            yield return new ValidationResult(
                "Doğum tarihi zorunludur.", [nameof(DogumTarihi)]);
        }
        else if (DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult(
                "Doğum tarihi gelecekte olamaz.", [nameof(DogumTarihi)]);
        }
        else if (DogumTarihi < DateOnly.FromDateTime(DateTime.Today).AddYears(-EnFazlaYas))
        {
            yield return new ValidationResult(
                $"Doğum tarihi {EnFazlaYas} yıldan eski olamaz.", [nameof(DogumTarihi)]);
        }

        if (Kilo <= 0)
        {
            yield return new ValidationResult(
                "Kilo sıfırdan büyük olmalıdır.", [nameof(Kilo)]);
        }
        else if (Kilo > EnFazlaKilo)
        {
            yield return new ValidationResult(
                $"Kilo en fazla {EnFazlaKilo} olabilir.", [nameof(Kilo)]);
        }
    }
}
