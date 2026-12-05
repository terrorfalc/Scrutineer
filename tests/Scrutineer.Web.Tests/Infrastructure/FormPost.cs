using System.Text.RegularExpressions;

namespace Scrutineer.Web.Tests.Infrastructure;

internal static partial class FormPost
{
    /// <summary>GETs the page for its antiforgery token, then posts the fields as the named form.</summary>
    public static async Task<HttpResponseMessage> PostAsync(
        HttpClient client, string url, string formName, IDictionary<string, string> fields)
    {
        var html = await client.GetStringAsync(url);
        var token = TokenInput().Match(html);
        if (!token.Success)
            throw new InvalidOperationException($"No antiforgery token on {url}.");

        var form = new Dictionary<string, string>(fields)
        {
            ["_handler"] = formName,
            ["__RequestVerificationToken"] = token.Groups["token"].Value,
        };
        return await client.PostAsync(url, new FormUrlEncodedContent(form));
    }

    [GeneratedRegex("""<input[^>]*name="__RequestVerificationToken"[^>]*value="(?<token>[^"]+)""")]
    private static partial Regex TokenInput();
}
