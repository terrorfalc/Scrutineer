using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Text.RegularExpressions;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Pages;

public class LogUsePageTests
{
    [Test]
    public async Task Logging_a_track_day_returns_to_the_checklist()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var response = await FormPost.PostAsync(client, $"/cars/{carId}/log", "log-use",
            new Dictionary<string, string>
            {
                ["Input.UseTypeId"] = "1",
                ["Input.Date"] = "2027-06-01",
                ["Input.Venue"] = "Snetterton",
                ["Input.Intensity"] = "Typical",
            });

        await using var ctx = factory.NewContext();
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location!.AbsolutePath, Is.EqualTo($"/cars/{carId}"));
        Assert.That(await ctx.Uses.CountAsync(u => u.CarId == carId), Is.EqualTo(1));
    }

    [Test]
    public async Task With_only_track_days_there_is_no_type_to_choose()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var html = await client.GetStringAsync($"/cars/{carId}/log");

        Assert.That(html, Does.Not.Contain("What was it?"));
        Assert.That(Regex.IsMatch(html, "<input[^>]*type=\"radio\"[^>]*name=\"Input.UseTypeId\""), Is.False);
        Assert.That(Regex.IsMatch(html, "<input[^>]*type=\"hidden\"[^>]*name=\"Input.UseTypeId\"[^>]*value=\"1\""), Is.True);
    }

    [Test]
    public async Task Last_used_type_is_preselected()
    {
        using var factory = new ScrutineerAppFactory();
        factory.AddSprintUseType();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        await using (var ctx = factory.NewContext())
        {
            ctx.Uses.Add(new UseRecord
            {
                CarId = carId, UseTypeId = TestUseTypes.Sprint, Date = new DateOnly(2027, 5, 20),
                Intensity = Intensity.Typical, RecordedAtUtc = new DateTime(2027, 5, 20, 18, 0, 0, DateTimeKind.Utc),
            });
            await ctx.SaveChangesAsync();
        }
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var html = await client.GetStringAsync($"/cars/{carId}/log");

        Assert.That(RadioTag(html, "Input.UseTypeId", TestUseTypes.Sprint), Does.Contain("checked"));
        Assert.That(RadioTag(html, "Input.UseTypeId", UseTypeIds.TrackDay), Does.Not.Contain("checked"));
        Assert.That(RadioTag(html, "Input.Intensity", "Typical"), Does.Contain("checked"));
    }

    [Test]
    public async Task A_date_in_the_future_shows_beside_the_date_field()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var response = await FormPost.PostAsync(client, $"/cars/{carId}/log", "log-use",
            new Dictionary<string, string>
            {
                ["Input.UseTypeId"] = "1", ["Input.Date"] = "2027-07-01", ["Input.Intensity"] = "Typical",
            });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("That date is in the future."));
    }

    private static string RadioTag(string html, string name, object value)
        => Regex.Matches(html, "<input[^>]*type=\"radio\"[^>]*>")
            .Select(m => m.Value)
            .Single(tag => tag.Contains($"name=\"{name}\"") && tag.Contains($"value=\"{value}\""));
}
