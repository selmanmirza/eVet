using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using eVet.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace eVet.Mcp;

public class McpBasicAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly UserManager<ApplicationUser> _userManager;

    public McpBasicAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        UserManager<ApplicationUser> userManager)
        : base(options, logger, encoder)
    {
        _userManager = userManager;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var headerDegeri))
            return AuthenticateResult.NoResult();

        if (!AuthenticationHeaderValue.TryParse(headerDegeri, out var authHeader))
            return AuthenticateResult.Fail("Geçersiz Authorization başlığı.");

        if (!"Basic".Equals(authHeader.Scheme, StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        if (string.IsNullOrWhiteSpace(authHeader.Parameter))
            return AuthenticateResult.Fail("Kimlik bilgisi eksik.");

        string cozulen;
        try
        {
            var baytlar = Convert.FromBase64String(authHeader.Parameter);
            cozulen = Encoding.UTF8.GetString(baytlar);
        }
        catch
        {
            return AuthenticateResult.Fail("Kimlik bilgisi çözümlenemedi.");
        }

        var ayirici = cozulen.IndexOf(':');
        if (ayirici <= 0)
            return AuthenticateResult.Fail("Format 'email:sifre' olmalıdır.");

        var email = cozulen[..ayirici];
        var sifre = cozulen[(ayirici + 1)..];

        var kullanici = await _userManager.FindByEmailAsync(email);
        if (kullanici == null || !await _userManager.CheckPasswordAsync(kullanici, sifre))
            return AuthenticateResult.Fail("E-posta veya şifre hatalı.");

        var roller = await _userManager.GetRolesAsync(kullanici);
        var talepler = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kullanici.Id),
            new(ClaimTypes.Name, kullanici.UserName ?? kullanici.Email ?? email),
            new(ClaimTypes.Email, kullanici.Email ?? email)
        };

        foreach (var rol in roller)
            talepler.Add(new Claim(ClaimTypes.Role, rol));

        var kimlik = new ClaimsIdentity(talepler, Scheme.Name);
        var principal = new ClaimsPrincipal(kimlik);
        var bilet = new AuthenticationTicket(principal, Scheme.Name);

        return AuthenticateResult.Success(bilet);
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Basic realm=\"eVet MCP\"";
        return Task.CompletedTask;
    }
}