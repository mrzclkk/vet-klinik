using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class CalismaSaati : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Gün")]
    [Required(ErrorMessage = "Gün seçin.")]
    [EnumDataType(typeof(DayOfWeek), ErrorMessage = "Geçerli bir gün seçin.")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Açılış")]
    [Required(ErrorMessage = "Açılış saati zorunludur.")]
    [DataType(DataType.Time)]
    [DisplayFormat(DataFormatString = "{0:HH:mm}", ApplyFormatInEditMode = true)]
    public TimeOnly Acilis { get; set; }

    [Display(Name = "Kapanış")]
    [Required(ErrorMessage = "Kapanış saati zorunludur.")]
    [DataType(DataType.Time)]
    [DisplayFormat(DataFormatString = "{0:HH:mm}", ApplyFormatInEditMode = true)]
    public TimeOnly Kapanis { get; set; }

    // DayOfWeek Pazar ile başlar; listeler Pazartesi ile başlasın diye (veritabanına yazılmaz)
    public int HaftaSirasi => ((int)Gun + 6) % 7;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Kapanis <= Acilis)
        {
            yield return new ValidationResult(
                "Kapanış saati açılış saatinden sonra olmalıdır.", [nameof(Kapanis)]);
        }
    }
}
