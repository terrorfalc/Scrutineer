using Microsoft.AspNetCore.Authentication;

namespace Scrutineer.Web.Features.Shared;

public static class GoogleSignIn
{
    public const string Section = "Authentication:Google";

    /// <summary>
    /// Adds "Continue with Google" when both <c>Authentication:Google:ClientId</c> and <c>ClientSecret</c> are set.
    /// Without them the app runs with email and password sign-in only.
    /// </summary>
    public static AuthenticationBuilder AddGoogleSignIn(this AuthenticationBuilder authentication, IConfiguration configuration)
    {
        var clientId = configuration[$"{Section}:ClientId"];
        var clientSecret = configuration[$"{Section}:ClientSecret"];
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
            return authentication;

        return authentication.AddGoogle(options =>
        {
            options.ClientId = clientId;
            options.ClientSecret = clientSecret;
        });
    }
}
