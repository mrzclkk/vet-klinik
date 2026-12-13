using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VetKlinik.Models;

namespace VetKlinik.Security;

public sealed class McpApiKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    UserManager<ApplicationUser> userManager,
    IUserClaimsPrincipalFactory<ApplicationUser> claimsPrincipalFactory,
    McpApiKeyService mcpApiKeyService)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "McpApiKey";
    public const string PolicyName = "McpApiKey";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!AuthenticationHeaderValue.TryParse(Request.Headers.Authorization, out var authorization)
            || !string.Equals(authorization.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(authorization.Parameter))
        {
            return AuthenticateResult.NoResult();
        }

        var apiKey = authorization.Parameter;
        if (apiKey.Length > 128 || !apiKey.StartsWith(McpApiKeyService.Prefix, StringComparison.Ordinal))
            return AuthenticateResult.Fail("Invalid MCP access key.");

        var apiKeyHash = mcpApiKeyService.Hash(apiKey);
        var user = await userManager.Users
            .SingleOrDefaultAsync(candidate => candidate.McpApiKeyHash == apiKeyHash, Context.RequestAborted);

        if (user is null || await userManager.IsLockedOutAsync(user))
            return AuthenticateResult.Fail("Invalid MCP access key.");

        var originalPrincipal = await claimsPrincipalFactory.CreateAsync(user);
        var identities = originalPrincipal.Identities
            .Select(identity => new ClaimsIdentity(
                identity.Claims, Scheme.Name, identity.NameClaimType, identity.RoleClaimType))
            .ToList();

        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identities), Scheme.Name);
        return AuthenticateResult.Success(ticket);
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";
        return Task.CompletedTask;
    }

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }
}
