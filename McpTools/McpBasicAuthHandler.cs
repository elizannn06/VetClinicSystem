using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetClinicSystem.Models;

namespace VetClinicSystem.McpTools;

public class McpBasicAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "McpBasic";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!AuthenticationHeaderValue.TryParse(Request.Headers.Authorization, out var header)
            || !header.Scheme.Equals("Basic", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrEmpty(header.Parameter))
            return AuthenticateResult.NoResult();

        string credentials;
        try
        {
            credentials = Encoding.UTF8.GetString(Convert.FromBase64String(header.Parameter));
        }
        catch (FormatException)
        {
            return AuthenticateResult.Fail("Geçersiz yetkilendirme başlığı.");
        }

        var separator = credentials.IndexOf(':');
        if (separator <= 0) return AuthenticateResult.Fail("Geçersiz yetkilendirme başlığı.");

        var user = await userManager.FindByEmailAsync(credentials[..separator]);
        if (user == null) return AuthenticateResult.Fail("E-posta veya parola hatalı.");

        // lockoutOnFailure: art arda hatalı denemede hesap kilitlenir, kilitli hesap da reddedilir
        var check = await signInManager.CheckPasswordSignInAsync(user, credentials[(separator + 1)..], lockoutOnFailure: true);
        if (!check.Succeeded) return AuthenticateResult.Fail("E-posta veya parola hatalı.");

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName!)
        };
        claims.AddRange((await userManager.GetRolesAsync(user)).Select(r => new Claim(ClaimTypes.Role, r)));

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));
        return AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.Headers.WWWAuthenticate = "Basic realm=\"VetClinic MCP\"";
        return base.HandleChallengeAsync(properties);
    }
}