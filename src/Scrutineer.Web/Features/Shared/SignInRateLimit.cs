using System.Threading.RateLimiting;

namespace Scrutineer.Web.Features.Shared;

public static class SignInRateLimit
{
    private const string SignInPath = "/Account/Login";

    /// <summary>Limits sign-in attempts (POST only) to 10 a minute per remote address; everything else is unlimited.</summary>
    public static IServiceCollection AddSignInRateLimit(this IServiceCollection services)
        => services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                IsSignInPost(context.Request)
                    ? RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        factory: _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 })
                    : RateLimitPartition.GetNoLimiter("other"));
        });

    private static bool IsSignInPost(HttpRequest request)
        => HttpMethods.IsPost(request.Method)
           && request.Path.Equals(SignInPath, StringComparison.OrdinalIgnoreCase);
}
