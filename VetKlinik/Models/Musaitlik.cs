using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Musaitlik : IValidatableObject
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Gün")]
    [Required(ErrorMessage = "Gün seçin.")]
    [EnumDataType(typeof(DayOfWeek), ErrorMessage = "Geçerli bir gün seçin.")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç")]
    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [DataType(DataType.Time)]
    [DisplayFormat(DataFormatString = "{0:HH:mm}", ApplyFormatInEditMode = true)]
    public TimeOnly Baslangic { get; set; }

    [Display(Name = "Bitiş")]
    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [DataType(DataType.Time)]
    [DisplayFormat(DataFormatString = "{0:HH:mm}", ApplyFormatInEditMode = true)]
    public TimeOnly Bitis { get; set; }

    // Listeler Pazartesi ile başlasın diye (veritabanına yazılmaz)
    public int HaftaSirasi => ((int)Gun + 6) % 7;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Bitis <= Baslangic)
        {
            yield return new ValidationResult(
                "Bitiş saati başlangıç saatinden sonra olmalıdır.", [nameof(Bitis)]);
        }
    }
}
