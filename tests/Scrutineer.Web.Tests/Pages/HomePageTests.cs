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
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("href=\"/\">Back to your car"));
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

    [Test]
    public async Task Pads_never_checked_come_due_after_the_first_outing_since_they_were_added()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        await using (var ctx = factory.NewContext())
        {
            var car = await ctx.Cars.Include(c => c.Items).Include(c => c.Uses).SingleAsync(c => c.Id == carId);
            foreach (var item in car.Items)
                (item.AddedOn, item.AddedAtUtc) = (new DateOnly(2027, 5, 1), new DateTime(2027, 5, 1, 9, 0, 0, DateTimeKind.Utc));
            car.Uses.Add(new UseRecord
            {
                UseTypeId = UseTypeIds.TrackDay, Date = new DateOnly(2027, 5, 20), Venue = "Snetterton", Intensity = Intensity.Typical,
                RecordedAtUtc = new DateTime(2027, 5, 20, 18, 0, 0, DateTimeKind.Utc),
            });
            await ctx.SaveChangesAsync();
        }
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/cars/{carId}"));

        var toDo = html[..html.IndexOf("Needs a starting point</h2>", StringComparison.Ordinal)];
        Assert.That(toDo, Does.Contain("Brake pads (rear)"));
        Assert.That(toDo, Does.Contain("check after Snetterton"));
        Assert.That(html, Does.Contain($"href=\"/cars/{carId}/setup\">Starting points"));
    }

    [Test]
    public async Task All_checks_fine_ticks_off_the_routine_checks_and_nothing_else()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        await Arrange(factory, carId);
        await using (var ctx = factory.NewContext())
        {
            var pads = await ctx.Items.Where(i => i.CarId == carId && i.Name.StartsWith("Brake pads")).ToListAsync();
            foreach (var item in pads)
                item.Entries.Add(new LogEntryRecord { Date = new DateOnly(2027, 5, 1), Outcome = LogOutcome.Replaced, RecordedAtUtc = new DateTime(2027, 5, 1, 9, 0, 0, DateTimeKind.Utc) });
            await ctx.SaveChangesAsync();
        }
        using var client = factory.CreateClientFor(TestDatabase.UserA);
        var page = WebUtility.HtmlDecode(await client.GetStringAsync($"/cars/{carId}"));
        Assert.That(page, Does.Contain("All 2 checks fine"));
        var ids = ItemIds(factory, carId, "Brake pads (front)", "Brake pads (rear)");

        var response = await FormPost.PostAsync(client, $"/cars/{carId}", "tick-checks",
            new Dictionary<string, string> { ["CheckIds[0]"] = ids[0].ToString(), ["CheckIds[1]"] = ids[1].ToString() });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        await using var check = factory.NewContext();
        var entries = await check.Entries.Where(e => e.Date == new DateOnly(2027, 6, 1)).ToListAsync();
        Assert.That(entries.Select(e => e.ServiceItemId), Is.EquivalentTo(ids));
        Assert.That(entries.All(e => e.Outcome == LogOutcome.Checked), Is.True);
        var after = WebUtility.HtmlDecode(await client.GetStringAsync($"/cars/{carId}"));
        Assert.That(after, Does.Not.Contain("checks fine"));
        Assert.That(after, Does.Contain("Gearbox oil"), "the overdue service item is still to do");
    }

    [Test]
    public async Task All_checks_fine_ignores_items_that_are_not_routine_checks_or_not_yours()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        await Arrange(factory, carId);
        var gearbox = ItemIds(factory, carId, "Gearbox oil")[0];
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        await FormPost.PostAsync(client, $"/cars/{carId}", "tick-checks", new Dictionary<string, string> { ["CheckIds[0]"] = gearbox.ToString() });

        await using var check = factory.NewContext();
        Assert.That(await check.Entries.CountAsync(e => e.ServiceItemId == gearbox), Is.EqualTo(1), "only the arranged entry");
    }

    private static int[] ItemIds(ScrutineerAppFactory factory, int carId, params string[] names)
    {
        using var ctx = factory.NewContext();
        return names.Select(n => ctx.Items.Single(i => i.CarId == carId && i.Name == n).Id).ToArray();
    }

    [Test]
    public async Task Pads_past_their_usual_life_are_shown_outside_all_good()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        await Arrange(factory, carId);
        await using (var ctx = factory.NewContext())
        {
            // Front pads last about 4 track days; replaced before all four arranged track days, checked after the last.
            var pads = await ctx.Items.Include(i => i.Entries).SingleAsync(i => i.CarId == carId && i.Name == "Brake pads (front)");
            pads.Entries.Add(new LogEntryRecord { Date = new DateOnly(2027, 1, 1), Outcome = LogOutcome.Replaced, RecordedAtUtc = new DateTime(2027, 1, 1, 9, 0, 0, DateTimeKind.Utc) });
            pads.Entries.Add(new LogEntryRecord { Date = new DateOnly(2027, 5, 21), Outcome = LogOutcome.Checked, RecordedAtUtc = new DateTime(2027, 5, 21, 9, 0, 0, DateTimeKind.Utc) });
            await ctx.SaveChangesAsync();
        }
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/cars/{carId}"));

        var look = html.IndexOf("Worth a close look", StringComparison.Ordinal);
        Assert.That(look, Is.GreaterThan(-1));
        Assert.That(html.IndexOf("Brake pads (front)", look, StringComparison.Ordinal), Is.LessThan(html.IndexOf("All good", StringComparison.Ordinal)));
        Assert.That(html, Does.Contain("past its usual life, check closely"));
    }

    [Test]
    public async Task Root_opens_the_car_looked_at_last_and_the_car_page_offers_to_add_another()
    {
        using var factory = new ScrutineerAppFactory();
        var elise = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var caterham = await factory.AddTemplateCarAsync(TestDatabase.UserA, "Caterham");
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/cars/{caterham}"));
        Assert.That(html, Does.Contain("href=\"/cars/add\">+ Add a car"));
        Assert.That(html, Does.Contain($"href=\"/cars/{caterham}/edit\">Edit car"));
        Assert.That((await client.GetAsync("/")).Headers.Location!.AbsolutePath, Is.EqualTo($"/cars/{caterham}"));

        await client.GetStringAsync($"/cars/{elise}");
        Assert.That((await client.GetAsync("/")).Headers.Location!.AbsolutePath, Is.EqualTo($"/cars/{elise}"));
    }

    [Test]
    public async Task Editing_and_removing_a_car_through_its_pages()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var saved = await FormPost.PostAsync(client, $"/cars/{carId}/edit", "edit-car", new Dictionary<string, string> { ["Input.Name"] = "Elise S1" });
        Assert.That(saved.Headers.Location!.AbsolutePath, Is.EqualTo($"/cars/{carId}"));
        Assert.That(await client.GetStringAsync($"/cars/{carId}"), Does.Contain("Elise S1"));

        var confirm = WebUtility.HtmlDecode(await client.GetStringAsync($"/cars/{carId}/remove"));
        Assert.That(confirm, Does.Contain("Remove Elise S1 and its items? This can't be undone."));
        var removed = await FormPost.PostAsync(client, $"/cars/{carId}/remove", "remove-car", new Dictionary<string, string>());
        Assert.That(removed.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That((await client.GetAsync($"/cars/{carId}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await client.GetAsync("/")).Headers.Location!.AbsolutePath, Is.EqualTo("/cars/add"));
    }

    [TestCase("edit")]
    [TestCase("remove")]
    public async Task Another_users_car_pages_are_404(string page)
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        using var client = factory.CreateClientFor(TestDatabase.UserB);

        Assert.That((await client.GetAsync($"/cars/{carId}/{page}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }
}
