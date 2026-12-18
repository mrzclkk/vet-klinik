using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.Mcp;
using VetKlinik.Models;
using VetKlinik.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews(options =>
{
    var mesajlar = options.ModelBindingMessageProvider;
    mesajlar.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
    mesajlar.SetAttemptedValueIsInvalidAccessor((deger, _) => $"'{deger}' geçerli bir değer değil.");
    mesajlar.SetValueMustBeANumberAccessor(alan => $"{alan} sayı olmalıdır.");
});

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        // Birden çok liste birlikte çekilirken satırlar birbiriyle çarpılıp çoğalmasın
        sqlite => sqlite.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // Ödevdeki test parolası ("sau") kabul edilsin diye parola kuralları gevşetildi
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 1;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// Silinen hesabın açık oturumu en geç bir dakika içinde kapansın (varsayılan 30 dakika)
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.FromMinutes(1));

builder.Services
    .AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpApiKeyAuthenticationHandler>(
        McpApiKeyAuthenticationHandler.SchemeName, _ => { });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(McpApiKeyAuthenticationHandler.PolicyName, policy =>
    {
        policy.AddAuthenticationSchemes(McpApiKeyAuthenticationHandler.SchemeName);
        policy.RequireAuthenticatedUser();
    });
});

builder.Services.AddSingleton<McpApiKeyService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<HayvanSahibiTools>()
    .WithTools<KlinikTools>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";

    // API ve MCP istekleri giriş sayfasına yönlendirilmek yerine uygun HTTP durum kodu dönmeli
    options.Events.OnRedirectToLogin = context =>
    {
        if (ApiVeyaMcpIstegiMi(context.Request.Path))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
        // Yalnızca yöneticilere açık sayfalar yönetici girişine, diğerleri kullanıcı girişine gider
        var yoneticiSayfasi = context.HttpContext.GetEndpoint()?.Metadata
            .GetOrderedMetadata<IAuthorizeData>()
            .Any(yetki => yetki.Roles == Roller.Admin) == true;
        context.Response.Redirect(yoneticiSayfasi
            ? context.RedirectUri.Replace("/Account/Login", "/Account/AdminLogin")
            : context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (ApiVeyaMcpIstegiMi(context.Request.Path))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

builder.Services.AddScoped<IRandevuService, RandevuService>();
builder.Services.AddSingleton<FotografService>();

// Sohbet asistanı, MCP araç sınıflarını da kullanır
builder.Services.AddScoped<KlinikTools>();
builder.Services.AddScoped<HayvanSahibiTools>();
builder.Services.AddScoped<YonetimAraclari>();
builder.Services.AddScoped<SohbetService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Bulunamayan sayfalarda boş ekran yerine hata sayfası gösterilir; API ve MCP yalnızca durum kodu döner
app.UseWhen(
    context => !ApiVeyaMcpIstegiMi(context.Request.Path),
    dal => dal.UseStatusCodePagesWithReExecute("/Home/Error/{0}"));

app.UseHttpsRedirection();
// Tarih ve para her bilgisayarda Türkçe biçimde görünsün
app.UseRequestLocalization("tr-TR");
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapMcp("/mcp")
    .RequireAuthorization(McpApiKeyAuthenticationHandler.PolicyName);

using (var scope = app.Services.CreateScope())
{
    await IdentitySeed.BaslatAsync(scope.ServiceProvider);
}

app.Run();

static bool ApiVeyaMcpIstegiMi(PathString path) =>
    path.StartsWithSegments("/api") || path.StartsWithSegments("/mcp");
