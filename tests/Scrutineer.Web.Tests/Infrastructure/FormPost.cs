using Microsoft.EntityFrameworkCore;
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

    /// <summary>GETs the page and keeps its antiforgery token, so the post can happen after something else changes.</summary>
    public static async Task<PreparedForm> PrepareAsync(HttpClient client, string url)
    {
        var html = await client.GetStringAsync(url);
        var token = TokenInput().Match(html);
        if (!token.Success)
            throw new InvalidOperationException($"No antiforgery token on {url}.");
        return new PreparedForm(client, url, token.Groups["token"].Value);
    }

    internal sealed record PreparedForm(HttpClient Client, string Url, string Token)
    {
        public Task<HttpResponseMessage> PostAsync(string formName, IDictionary<string, string> fields)
            => Client.PostAsync(Url, new FormUrlEncodedContent(new Dictionary<string, string>(fields)
            {
                ["_handler"] = formName,
                ["__RequestVerificationToken"] = Token,
            }));
    }

    [GeneratedRegex("""<input[^>]*name="__RequestVerificationToken"[^>]*value="(?<token>[^"]+)""")]
    private static partial Regex TokenInput();
}

internal static class OwnershipArrangement
{
    /// <summary>Hands the car to another user, as if it had been theirs when the page was first loaded.</summary>
    public static async Task TransferCarAsync(ScrutineerAppFactory factory, int carId, string newOwnerId)
    {
        await using var ctx = factory.NewContext();
        var car = await ctx.Cars.SingleAsync(c => c.Id == carId);
        car.OwnerId = newOwnerId;
        await ctx.SaveChangesAsync();
    }
}
