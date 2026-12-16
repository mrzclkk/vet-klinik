using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Mcp;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

public class AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ApplicationDbContext dbContext,
    McpApiKeyService mcpApiKeyService) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return YerelAdreseYonlendir(returnUrl);

        ViewData["ReturnUrl"] = returnUrl;
        return View(new RegisterViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
            return View(model);

        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            AdSoyad = model.AdSoyad.Trim()
        };

        var createResult = await userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            KimlikHatalariniEkle(createResult);
            return View(model);
        }

        var roleResult = await userManager.AddToRoleAsync(user, Roller.Uye);
        if (!roleResult.Succeeded)
        {
            KimlikHatalariniEkle(roleResult);
            return View(model);
        }

        await transaction.CommitAsync();
        await signInManager.SignInAsync(user, isPersistent: false);

        return YerelAdreseYonlendir(returnUrl);
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return YerelAdreseYonlendir(returnUrl);

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
            return View(model);

        var hata = await GirisYapAsync(model, yoneticiGirisi: false);
        if (hata is null)
            return YerelAdreseYonlendir(returnUrl);

        ModelState.AddModelError(string.Empty, hata);
        return View(model);
    }

    // Yöneticilerin ayrı giriş sayfası; üye ve veteriner hesapları buradan giremez
    [AllowAnonymous]
    [HttpGet]
    public IActionResult AdminLogin(string? returnUrl = null)
    {
        if (User.IsInRole(Roller.Admin))
            return YoneticiyiYonlendir(returnUrl);

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdminLogin(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
            return View(model);

        var hata = await GirisYapAsync(model, yoneticiGirisi: true);
        if (hata is null)
            return YoneticiyiYonlendir(returnUrl);

        ModelState.AddModelError(string.Empty, hata);
        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        Response.Headers.CacheControl = "no-store";
        var user = await userManager.GetUserAsync(User);
        return user is null
            ? Challenge()
            : View(new ProfileViewModel(user.AdSoyad, user.Email ?? "", user.McpApiKeyHash is not null));
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateMcpApiKey()
    {
        Response.Headers.CacheControl = "no-store";
        var user = await userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var hadMcpApiKey = user.McpApiKeyHash is not null;
        var apiKey = mcpApiKeyService.Generate();
        user.McpApiKeyHash = mcpApiKeyService.Hash(apiKey);
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            KimlikHatalariniEkle(result);
            return View("Profile", new ProfileViewModel(
                user.AdSoyad, user.Email ?? "", hadMcpApiKey));
        }

        return View("Profile", new ProfileViewModel(
            user.AdSoyad, user.Email ?? "", hasMcpApiKey: true, generatedMcpApiKey: apiKey));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied() => View();

    // Başarılıysa oturumu açıp null, değilse gösterilecek hata mesajını döner
    private async Task<string?> GirisYapAsync(LoginViewModel model, bool yoneticiGirisi)
    {
        const string hataliBilgi = "E-posta veya şifre hatalı.";

        var user = await userManager.FindByEmailAsync(model.Email.Trim());
        if (user is null)
            return hataliBilgi;

        var result = await signInManager.CheckPasswordSignInAsync(user, model.Password, lockoutOnFailure: true);
        if (result.IsLockedOut)
            return "Hesabınız geçici olarak kilitlendi. Daha sonra tekrar deneyin.";
        if (!result.Succeeded)
            return hataliBilgi;

        // Rol uyarısı yalnızca şifre doğruysa verilir; hangi e-postanın yönetici olduğu dışarı sızmaz
        if (await userManager.IsInRoleAsync(user, Roller.Admin) != yoneticiGirisi)
            return yoneticiGirisi
                ? "Bu hesap yönetici hesabı değil. Kullanıcı girişini kullanın."
                : "Yönetici hesapları yönetici girişi sayfasından giriş yapar.";

        await signInManager.SignInAsync(user, model.RememberMe);
        return null;
    }

    private IActionResult YoneticiyiYonlendir(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction("Index", "Admin");

    private IActionResult YerelAdreseYonlendir(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction("Index", "Home");

    private void KimlikHatalariniEkle(IdentityResult result)
    {
        // E-posta aynı zamanda kullanıcı adı olduğu için Identity aynı hatayı iki kez döner
        var mesajlar = result.Errors
            .Select(error => error.Code is "DuplicateEmail" or "DuplicateUserName"
                ? "Bu e-posta adresi zaten kayıtlı."
                : error.Description)
            .Distinct();
        foreach (var mesaj in mesajlar)
            ModelState.AddModelError(string.Empty, mesaj);
    }
}