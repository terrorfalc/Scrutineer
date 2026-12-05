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
        Assert.That(html.IndexOf("Brake fluid", StringComparison.Ordinal),
            Is.LessThan(html.IndexOf("Battery and kill switch", StringComparison.Ordinal)));
    }

    // Same arrangement as GetChecklistTests: the clock is 1 June 2027.
    private static async Task Arrange(ScrutineerAppFactory factory, int carId)
    {
        factory.Time.SetUtcNow(new DateTimeOffset(2027, 6, 1, 12, 0, 0, TimeSpan.Zero));
        await using var ctx = factory.NewContext();
        var car = await ctx.Cars.Include(c => c.Items).Include(c => c.Uses).SingleAsync(c => c.Id == carId);

        Entry(car, "Brake fluid", new DateOnly(2027, 1, 1));
        foreach (var date in new[] { new DateOnly(2027, 2, 10), new(2027, 3, 10), new(2027, 4, 10), new(2027, 5, 20) })
            car.Uses.Add(new UseRecord
            {
                UseTypeId = UseTypeIds.TrackDay, Date = date, Intensity = Intensity.Typical,
                RecordedAtUtc = date.ToDateTime(new TimeOnly(18, 0), DateTimeKind.Utc),
            });
        Entry(car, "Wheel nut torque check", new DateOnly(2027, 5, 1));
        Entry(car, "Battery and kill switch", new DateOnly(2027, 5, 1));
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
            var harness = await ctx.Items.Include(i => i.Entries).SingleAsync(i => i.CarId == carId && i.Name == "Harness and seat check");
            harness.Entries.Add(new LogEntryRecord
            {
                Date = new DateOnly(2027, 5, 1), Outcome = LogOutcome.Checked,
                RecordedAtUtc = new DateTime(2027, 5, 1, 9, 0, 0, DateTimeKind.Utc),
            });
            await ctx.SaveChangesAsync();
        }
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var html = await client.GetStringAsync($"/cars/{carId}/setup");

        Assert.That(html, Does.Contain("Harness"));
    }
}
