using System.Globalization;

namespace Scrutineer.Web.Features.Cars;

/// <summary>Remembers, on this device only, which car the owner last looked at, so "/" opens it again.</summary>
public static class LastCarCookie
{
    public const string Name = "scrutineer-car";

    public static int? Read(HttpContext? http)
        => int.TryParse(http?.Request.Cookies[Name], NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : null;

    public static void Write(HttpContext? http, int carId)
    {
        if (http is null || http.Response.HasStarted)
            return;
        http.Response.Cookies.Append(Name, carId.ToString(CultureInfo.InvariantCulture), new CookieOptions
        {
            HttpOnly = true,
            Secure = http.Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            IsEssential = true,
            MaxAge = TimeSpan.FromDays(365),
        });
    }
}
