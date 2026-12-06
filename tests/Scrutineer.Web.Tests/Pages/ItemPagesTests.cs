using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Pages;

public class ItemPagesTests
{
    [Test]
    public async Task Edit_with_everything_blank_shows_the_form_message()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(factory, carId, "Brake fluid");
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var response = await FormPost.PostAsync(client, $"/items/{itemId}/edit", "edit-item",
            new Dictionary<string, string> { ["Input.Name"] = "Brake fluid", ["Input.Kind"] = "Service", ["Input.TimeUnit"] = "Months" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()),
            Does.Contain("Say how long this item lasts: outings, road miles or time."));
    }

    [Test]
    public async Task Edit_with_zero_shows_the_field_message_not_an_error_page()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(factory, carId, "Brake fluid");
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var response = await FormPost.PostAsync(client, $"/items/{itemId}/edit", "edit-item",
            new Dictionary<string, string>
            {
                ["Input.Name"] = "Brake fluid", ["Input.Kind"] = "Service",
                ["Input.TimeAmount"] = "0", ["Input.TimeUnit"] = "Months",
            });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()),
            Does.Contain("Enter how many days, months or years, 1 or more, or leave it blank."));
    }

    [Test]
    public async Task With_only_track_days_the_outings_count_is_in_track_days_with_no_type_filter()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(factory, carId, "Brake fluid");
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var html = await client.GetStringAsync($"/items/{itemId}/edit");

        Assert.That(Regex.IsMatch(html, "name=\"Input.OutingsCount\"[^>]*/>\\s*<span>track days</span>"), Is.True);
        Assert.That(html, Does.Not.Contain("name=\"Input.OutingsUseTypeIds\""));
        Assert.That(html, Does.Not.Contain("Other kinds of outing"));
    }

    [Test]
    public async Task With_another_use_type_the_outings_count_can_be_filtered_by_type()
    {
        using var factory = new ScrutineerAppFactory();
        factory.AddSprintUseType();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(factory, carId, "Brake fluid");
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var html = await client.GetStringAsync($"/items/{itemId}/edit");

        Assert.That(Regex.IsMatch(html, "name=\"Input.OutingsCount\"[^>]*/>\\s*<span>outings</span>"), Is.True);
        Assert.That(html, Does.Contain($"name=\"Input.OutingsUseTypeIds\" value=\"{TestUseTypes.Sprint}\""));
        Assert.That(html, Does.Contain("Other kinds of outing"));
    }

    [Test]
    public async Task Edit_saves_the_new_life_and_goes_to_the_item()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(factory, carId, "Brake fluid");
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var response = await FormPost.PostAsync(client, $"/items/{itemId}/edit", "edit-item",
            new Dictionary<string, string>
            {
                ["Input.Name"] = "Brake fluid", ["Input.Kind"] = "Service", ["Input.WearLife[1]"] = "2",
                ["Input.TimeAmount"] = "18", ["Input.TimeUnit"] = "Months",
                ["Input.OutingsCount"] = "5", ["Input.OutingsUseTypeIds"] = "1", ["Input.WearGuideOnly"] = "true",
            });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location!.AbsolutePath, Is.EqualTo($"/items/{itemId}"));
        await using var ctx = factory.NewContext();
        var item = await ctx.Items.Include(i => i.Limits).ThenInclude(l => ((WearLimitRecord)l).Lives).AsSplitQuery()
            .SingleAsync(i => i.Id == itemId);
        Assert.That(item.Limits.OfType<TimeLimitRecord>().Single().Amount, Is.EqualTo(18));
        var wear = item.Limits.OfType<WearLimitRecord>().Single();
        Assert.That(wear.Lives.Single().Life, Is.EqualTo(2m));
        Assert.That(wear.GuideOnly, Is.True);
        Assert.That(item.Limits.OfType<OutingsLimitRecord>().Single().UseTypeIds, Is.EqualTo(new[] { 1 }));
    }

    [Test]
    public async Task Edit_keeps_every_ticked_outing_type()
    {
        using var factory = new ScrutineerAppFactory();
        factory.AddSprintUseType();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(factory, carId, "Brake fluid");
        using var client = factory.CreateClientFor(TestDatabase.UserA);
        var token = Regex.Match(await client.GetStringAsync($"/items/{itemId}/edit"),
            "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;

        // Ticked checkboxes with the same name arrive as repeated fields, which FormPost's dictionary can't carry.
        var response = await client.PostAsync($"/items/{itemId}/edit", new FormUrlEncodedContent(
        [
            new("_handler", "edit-item"), new("__RequestVerificationToken", token),
            new("Input.Name", "Brake fluid"), new("Input.Kind", "Service"), new("Input.TimeUnit", "Months"),
            new("Input.OutingsCount", "3"), new("Input.OutingsUseTypeIds", "1"), new("Input.OutingsUseTypeIds", TestUseTypes.Sprint.ToString()),
        ]));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        await using var ctx = factory.NewContext();
        var item = await ctx.Items.Include(i => i.Limits).SingleAsync(i => i.Id == itemId);
        Assert.That(item.Limits.OfType<OutingsLimitRecord>().Single().UseTypeIds, Is.EqualTo(new[] { UseTypeIds.TrackDay, TestUseTypes.Sprint }));
    }

    [Test]
    public async Task Add_creates_the_item_and_returns_to_the_checklist()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var response = await FormPost.PostAsync(client, $"/cars/{carId}/items/add", "add-item",
            new Dictionary<string, string>
            {
                ["Input.Name"] = "Diff oil", ["Input.Kind"] = "Service", ["Input.RoadMilesLife"] = "9000", ["Input.TimeUnit"] = "Months",
            });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location!.AbsolutePath, Is.EqualTo($"/cars/{carId}"));
        await using var ctx = factory.NewContext();
        Assert.That(await ctx.Items.AnyAsync(i => i.CarId == carId && i.Name == "Diff oil"), Is.True);
    }

    [Test]
    public async Task Remove_asks_before_deleting()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(factory, carId, "Brake fluid");
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/items/{itemId}/remove"));

        Assert.That(html, Does.Contain("This can't be undone."));
        await using var ctx = factory.NewContext();
        Assert.That(await ctx.Items.AnyAsync(i => i.Id == itemId), Is.True);
    }

    [Test]
    public async Task Remove_confirmed_deletes_the_item_and_returns_to_the_checklist()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(factory, carId, "Brake fluid");
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var response = await FormPost.PostAsync(client, $"/items/{itemId}/remove", "remove-item", new Dictionary<string, string>());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location!.AbsolutePath, Is.EqualTo($"/cars/{carId}"));
        await using var ctx = factory.NewContext();
        Assert.That(await ctx.Items.AnyAsync(i => i.Id == itemId), Is.False);
    }

    [Test]
    public async Task Detail_shows_percentage_used()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(factory, carId, "Brake fluid");
        await using (var ctx = factory.NewContext())
        {
            var car = await ctx.Cars.Include(c => c.Items).Include(c => c.Uses).SingleAsync(c => c.Id == carId);
            car.Items.Single(i => i.Id == itemId).Entries.Add(new LogEntryRecord
            {
                Date = new DateOnly(2027, 1, 1), Outcome = LogOutcome.Done,
                RecordedAtUtc = new DateTime(2027, 1, 1, 9, 0, 0, DateTimeKind.Utc),
            });
            car.Uses.Add(new UseRecord
            {
                UseTypeId = UseTypeIds.TrackDay, Date = new DateOnly(2027, 5, 20), Intensity = Intensity.Typical,
                RecordedAtUtc = new DateTime(2027, 5, 20, 18, 0, 0, DateTimeKind.Utc),
            });
            await ctx.SaveChangesAsync();
        }
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/items/{itemId}"));

        Assert.That(html, Does.Contain("33% used"));
        Assert.That(html, Does.Contain("/entries/"));
    }

    [Test]
    public async Task Another_users_item_pages_are_404()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(factory, carId, "Brake fluid");
        using var client = factory.CreateClientFor(TestDatabase.UserB);

        foreach (var url in new[] { $"/items/{itemId}", $"/items/{itemId}/edit", $"/items/{itemId}/remove", $"/cars/{carId}/items/add" })
            Assert.That((await client.GetAsync(url)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound), url);
    }

    private static async Task<int> ItemId(ScrutineerAppFactory factory, int carId, string name)
    {
        await using var ctx = factory.NewContext();
        return await ctx.Items.Where(i => i.CarId == carId && i.Name == name).Select(i => i.Id).SingleAsync();
    }

    [Test]
    public async Task Edit_with_an_undefined_time_unit_shows_the_message_and_the_car_still_loads()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(factory, carId, "Brake fluid");
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var response = await FormPost.PostAsync(client, $"/items/{itemId}/edit", "edit-item",
            new Dictionary<string, string>
            {
                ["Input.Name"] = "Brake fluid", ["Input.Kind"] = "Service",
                ["Input.TimeAmount"] = "12", ["Input.TimeUnit"] = "7",
            });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()), Does.Contain("Choose days, months or years."));
        Assert.That((await client.GetAsync($"/cars/{carId}")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [TestCase(0, "Remove Brake fluid? This")]
    [TestCase(1, "its 1 log entry?")]
    [TestCase(2, "its 2 log entries?")]
    public async Task Remove_confirmation_counts_log_entries_in_the_right_plural(int entries, string expected)
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var itemId = await ItemId(factory, carId, "Brake fluid");
        await using (var ctx = factory.NewContext())
        {
            var item = await ctx.Items.Include(i => i.Entries).SingleAsync(i => i.Id == itemId);
            for (var n = 0; n < entries; n++)
                item.Entries.Add(new LogEntryRecord
                {
                    Date = new DateOnly(2027, 5, 1 + n), Outcome = LogOutcome.Done,
                    RecordedAtUtc = new DateTime(2027, 5, 1 + n, 9, 0, 0, DateTimeKind.Utc),
                });
            await ctx.SaveChangesAsync();
        }
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/items/{itemId}/remove"));

        Assert.That(html, Does.Contain(expected));
        Assert.That(html, Does.Contain("This can't be undone."));
    }
}
