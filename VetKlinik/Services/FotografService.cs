namespace VetKlinik.Services;

// Evcil hayvan fotoğraflarını wwwroot/uploads/hayvanlar klasörüne kaydeder ve siler.
// Veritabanında yalnızca dosyanın yolu tutulur (EvcilHayvan.FotografYolu).
public class FotografService(IWebHostEnvironment ortam)
{
    public const long EnFazlaBoyut = 2 * 1024 * 1024;
    private const string Klasor = "uploads/hayvanlar";

    public async Task<string?> DogrulaAsync(IFormFile dosya)
    {
        if (dosya.Length > EnFazlaBoyut)
            return "Fotoğraf en fazla 2 MB olabilir.";

        return await UzantiBulAsync(dosya) is null
            ? "Fotoğraf JPG, PNG veya WEBP olmalıdır."
            : null;
    }

    // Dosya rastgele bir adla kaydedilir; kullanıcının verdiği ad kullanılmaz
    public async Task<string> KaydetAsync(IFormFile dosya)
    {
        var uzanti = await UzantiBulAsync(dosya)
            ?? throw new InvalidOperationException("Önce DogrulaAsync çağrılmalıdır.");
        var klasor = Path.Combine(ortam.WebRootPath, Klasor);
        Directory.CreateDirectory(klasor);

        var ad = Guid.NewGuid().ToString("N") + uzanti;
        await using var hedef = File.Create(Path.Combine(klasor, ad));
        await dosya.CopyToAsync(hedef);
        return $"/{Klasor}/{ad}";
    }

    public void Sil(string? yol)
    {
        if (string.IsNullOrEmpty(yol))
            return;

        // Yalnızca dosya adı alınır; yol başka bir klasörü gösteremez
        var dosya = Path.Combine(ortam.WebRootPath, Klasor, Path.GetFileName(yol));
        if (File.Exists(dosya))
            File.Delete(dosya);
    }

    // Tür, uzantıya göre değil dosyanın ilk baytlarına göre belirlenir.
    // Böylece adı .jpg yapılmış başka bir dosya kabul edilmez
    private static async Task<string?> UzantiBulAsync(IFormFile dosya)
    {
        var bas = new byte[12];
        await using var akis = dosya.OpenReadStream();
        var okunan = await akis.ReadAtLeastAsync(bas, bas.Length, throwOnEndOfStream: false);
        if (okunan < bas.Length)
            return null;

        if (bas[0] == 0xFF && bas[1] == 0xD8 && bas[2] == 0xFF)
            return ".jpg";
        if (bas.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return ".png";
        if (bas.AsSpan(0, 4).SequenceEqual("RIFF"u8) && bas.AsSpan(8, 4).SequenceEqual("WEBP"u8))
            return ".webp";
        return null;
    }
}
