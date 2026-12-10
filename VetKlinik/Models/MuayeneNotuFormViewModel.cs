using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class MuayeneNotuFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Muayene notu")]
    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    public string MuayeneNotu { get; set; } = "";
}
