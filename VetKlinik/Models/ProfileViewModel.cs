namespace VetKlinik.Models;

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
