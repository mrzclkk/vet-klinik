using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class RegisterViewModel
{
    [Required(ErrorMessage = "Ad soyad alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad soyad")]
    public string AdSoyad { get; set; } = "";

    [Required(ErrorMessage = "E-posta alanı zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Şifre alanı zorunludur.")]
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Şifreler eşleşmiyor.")]
    [Display(Name = "Şifre tekrarı")]
    public string ConfirmPassword { get; set; } = "";
}

public class LoginViewModel
{
    [Required(ErrorMessage = "E-posta alanı zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Şifre alanı zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = "";

    [Display(Name = "Oturum açık kalsın")]
    public bool RememberMe { get; set; }
}

public class ProfileViewModel(
    string adSoyad,
    string eposta,
    bool hasMcpApiKey,
    string? generatedMcpApiKey = null)
{
    public string AdSoyad { get; } = adSoyad;
    public string Eposta { get; } = eposta;
    public bool HasMcpApiKey { get; } = hasMcpApiKey;
    public string? GeneratedMcpApiKey { get; } = generatedMcpApiKey;
}
