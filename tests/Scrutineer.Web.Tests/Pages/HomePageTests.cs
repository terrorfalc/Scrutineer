using System.Net;
using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Pages;

public class HomePageTests
{
    [Test]
    public async Task Anonymous_visitors_are_sent_to_sign_in()
    {
        using var factory = new ScrutineerAppFactory();
        using var client = factory.CreateClientFor(null);

        var response = await client.GetAsync("/cars/1");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location!.ToString(), Does.Contain("/Account/Login"));
    }

    [Test]
    public async Task Another_users_car_is_404()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        using var client = factory.CreateClientFor(TestDatabase.UserB);

        var response = await client.GetAsync($"/cars/{carId}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Root_sends_a_new_user_to_add_a_car()
    {
        using var factory = new ScrutineerAppFactory();
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var response = await client.GetAsync("/");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location!.AbsolutePath, Is.EqualTo("/cars/add"));
    }

    [Test]
    public async Task Root_sends_an_owner_to_their_car()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var response = await client.GetAsync("/");

        Assert.That(response.Headers.Location!.AbsolutePath, Is.EqualTo($"/cars/{carId}"));
    }

    [Test]
    public async Task Car_home_lists_overdue_before_ok()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        await Arrange(factory, carId);
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/cars/{carId}"));

        Assert.That(html, Does.Contain("to do before next use"));
        Assert.That(html.IndexOf("Brake fluid", StringComparison.Ordinal), Is.GreaterThan(-1));
        Assert.That(html.IndexOf("Gearbox oil", StringComparison.Ordinal),
            Is.LessThan(html.IndexOf("Brake fluid", StringComparison.Ordinal)));
    }

    [Test]
    public async Task Car_home_folds_the_items_that_are_fine_and_pins_log_a_use()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        await Arrange(factory, carId);
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/cars/{carId}"));

        var fold = html.IndexOf("<details class=\"fold\">", StringComparison.Ordinal);
        Assert.That(fold, Is.GreaterThan(-1), "the fold is closed while there is something to do");
        Assert.That(html, Does.Contain("All good"));
        Assert.That(html.IndexOf("Brake fluid", StringComparison.Ordinal), Is.GreaterThan(fold));
        Assert.That(html, Does.Contain($"href=\"/cars/{carId}/log\">Log a use"));
        Assert.That(html, Does.Contain("data-from=\"network\""), "the offline note is there for the service worker to switch on");
    }

    [TestCase("/manifest.webmanifest", "manifest")]
    [TestCase("/sw.js", "javascript")]
    public async Task Home_screen_app_files_are_served(string path, string contentType)
    {
        using var factory = new ScrutineerAppFactory();
        using var client = factory.CreateClientFor(null);

        var response = await client.GetAsync(path);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Content.Headers.ContentType!.MediaType, Does.Contain(contentType));
    }

    // The clock is 1 June 2027. Gearbox oil (template order 5) is overdue by time; brake fluid (order 0) is fine.
    private static async Task Arrange(ScrutineerAppFactory factory, int carId)
    {
        factory.Time.SetUtcNow(new DateTimeOffset(2027, 6, 1, 12, 0, 0, TimeSpan.Zero));
        await using var ctx = factory.NewContext();
        var car = await ctx.Cars.Include(c => c.Items).Include(c => c.Uses).SingleAsync(c => c.Id == carId);

        Entry(car, "Brake fluid", new DateOnly(2027, 5, 1));
        Entry(car, "Gearbox oil", new DateOnly(2025, 1, 1));
        foreach (var date in new[] { new DateOnly(2027, 2, 10), new(2027, 3, 10), new(2027, 4, 10), new(2027, 5, 20) })
            car.Uses.Add(new UseRecord
            {
                UseTypeId = UseTypeIds.TrackDay, Date = date, Intensity = Intensity.Typical,
                RecordedAtUtc = date.ToDateTime(new TimeOnly(18, 0), DateTimeKind.Utc),
            });
        await ctx.SaveChangesAsync();
    }

    private static void Entry(CarRecord car, string item, DateOnly date)
        => car.Items.Single(i => i.Name == item).Entries.Add(new LogEntryRecord
        {
            Date = date, Outcome = LogOutcome.Done, RecordedAtUtc = date.ToDateTime(new TimeOnly(9, 0), DateTimeKind.Utc),
        });

    [Test]
    public async Task Setup_lists_an_item_that_has_only_a_checked_entry()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        await using (var ctx = factory.NewContext())
        {
            var tyres = await ctx.Items.Include(i => i.Entries).SingleAsync(i => i.CarId == carId && i.Name == "Tyres");
            tyres.Entries.Add(new LogEntryRecord
            {
                Date = new DateOnly(2027, 5, 1), Outcome = LogOutcome.Checked,
                RecordedAtUtc = new DateTime(2027, 5, 1, 9, 0, 0, DateTimeKind.Utc),
            });
            await ctx.SaveChangesAsync();
        }
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var html = await client.GetStringAsync($"/cars/{carId}/setup");

        Assert.That(html, Does.Contain("Tyres"));
    }
}
