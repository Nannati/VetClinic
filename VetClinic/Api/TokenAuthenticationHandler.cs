using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Api
{
    // Logs a request in from its "Authorization: Bearer vc_..." header.
    // Used by the REST API and the MCP server; the website itself uses the login cookie.
    public class TokenAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IApiTokenService tokens,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string SchemeName = "Token";

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            string? header = Request.Headers.Authorization;
            if (header is null || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                return AuthenticateResult.NoResult(); // no token: maybe the cookie logs the user in

            var userId = await tokens.FindUserIdAsync(header["Bearer ".Length..].Trim());
            if (userId is null)
                return AuthenticateResult.Fail("Invalid token.");

            var user = await userManager.FindByIdAsync(userId);
            if (user is null)
                return AuthenticateResult.Fail("Invalid token.");

            // A locked account can't use its tokens either.
            if (await userManager.IsLockedOutAsync(user))
                return AuthenticateResult.Fail("This account is locked.");

            // The same claims as a normal login (user id, name and roles),
            // so [Authorize(Roles = ...)] works the same way.
            var principal = await signInManager.CreateUserPrincipalAsync(user);
            var identity = new ClaimsIdentity(principal.Claims, SchemeName);
            return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
        }

        // 401 tells the client how to log in.
        protected override Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            Response.Headers.WWWAuthenticate = "Bearer";
            return Task.CompletedTask;
        }
    }

    // Names used with [Authorize] on the API and MCP endpoints.
    public static class ApiAuth
    {
        // API: a token, or the website's login cookie (handy for trying GET requests in the browser).
        public const string Schemes = $"{TokenAuthenticationHandler.SchemeName},Identity.Application";

        // MCP: tokens only. AI apps can't use the website's cookie.
        public const string McpPolicy = "McpToken";
    }
}
