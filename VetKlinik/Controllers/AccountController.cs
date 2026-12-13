using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Security;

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

        var result = await signInManager.PasswordSignInAsync(
            model.Email.Trim(),
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
            return YerelAdreseYonlendir(returnUrl);

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Hesabınız geçici olarak kilitlendi. Daha sonra tekrar deneyin.");
        }
        else
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
        }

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

    private IActionResult YerelAdreseYonlendir(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction("Index", "Home");

    private void KimlikHatalariniEkle(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            var message = error.Code is "DuplicateEmail" or "DuplicateUserName"
                ? "Bu e-posta adresi zaten kayıtlı."
                : error.Description;
            ModelState.AddModelError(string.Empty, message);
        }
    }
}