using System.Net;
using Microsoft.EntityFrameworkCore;
using Scrutineer.Domain.Items;
using Scrutineer.Domain.Usage;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Pages;

public class HistoryPagesTests
{
    [Test]
    public async Task History_lists_rows_with_links_to_their_edit_pages()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var (useId, readingId, entryId) = await AddOneOfEach(factory, carId);
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var html = await client.GetStringAsync($"/cars/{carId}/history");

        Assert.That(html, Does.Contain($"/uses/{useId}/edit"));
        Assert.That(html, Does.Contain($"/readings/{readingId}/edit"));
        Assert.That(html, Does.Contain($"/entries/{entryId}/edit"));
    }

    [Test]
    public async Task Delete_needs_confirmation()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var (useId, _, _) = await AddOneOfEach(factory, carId);
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/uses/{useId}/edit?delete=1"));

        Assert.That(html, Does.Contain("Delete this use?"));
        await using (var ctx = factory.NewContext())
            Assert.That(await ctx.Uses.AnyAsync(u => u.Id == useId), Is.True);

        var response = await FormPost.PostAsync(client, $"/uses/{useId}/edit?delete=1", "delete-use", new Dictionary<string, string>());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location!.AbsolutePath, Is.EqualTo($"/cars/{carId}/history"));
        await using var after = factory.NewContext();
        Assert.That(await after.Uses.AnyAsync(u => u.Id == useId), Is.False);
    }

    [Test]
    public async Task Saving_a_use_correction_returns_to_the_history()
    {
        using var factory = new ScrutineerAppFactory();
        factory.AddSprintUseType();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var (useId, _, _) = await AddOneOfEach(factory, carId);
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var response = await FormPost.PostAsync(client, $"/uses/{useId}/edit", "edit-use",
            new Dictionary<string, string>
            {
                ["Input.UseTypeId"] = TestUseTypes.Sprint.ToString(), ["Input.Date"] = "2027-05-21", ["Input.Venue"] = "Oulton", ["Input.Intensity"] = "Heavy",
            });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location!.AbsolutePath, Is.EqualTo($"/cars/{carId}/history"));
        await using var ctx = factory.NewContext();
        var use = await ctx.Uses.SingleAsync(u => u.Id == useId);
        Assert.That((use.UseTypeId, use.Venue, use.Intensity), Is.EqualTo((TestUseTypes.Sprint, "Oulton", Intensity.Heavy)));
    }

    [Test]
    public async Task Reading_and_entry_pages_save_and_delete()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var (_, readingId, entryId) = await AddOneOfEach(factory, carId);
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var saveReading = await FormPost.PostAsync(client, $"/readings/{readingId}/edit", "edit-reading",
            new Dictionary<string, string> { ["Input.Miles"] = "12500", ["Input.Date"] = "2027-05-20" });
        var saveEntry = await FormPost.PostAsync(client, $"/entries/{entryId}/edit", "edit-entry",
            new Dictionary<string, string> { ["Input.Outcome"] = "Done", ["Input.Date"] = "2027-05-02", ["Input.Notes"] = "Bled" });
        var deleteReading = await FormPost.PostAsync(client, $"/readings/{readingId}/edit?delete=1", "delete-reading", new Dictionary<string, string>());
        var deleteEntry = await FormPost.PostAsync(client, $"/entries/{entryId}/edit?delete=1", "delete-entry", new Dictionary<string, string>());

        foreach (var response in new[] { saveReading, saveEntry, deleteReading, deleteEntry })
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
            Assert.That(response.Headers.Location!.AbsolutePath, Is.EqualTo($"/cars/{carId}/history"));
        }
        await using var ctx = factory.NewContext();
        Assert.That(await ctx.Readings.AnyAsync(r => r.Id == readingId), Is.False);
        Assert.That(await ctx.Entries.AnyAsync(e => e.Id == entryId), Is.False);
    }

    [Test]
    public async Task Another_users_use_edit_page_is_404()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var (useId, readingId, entryId) = await AddOneOfEach(factory, carId);
        using var client = factory.CreateClientFor(TestDatabase.UserB);

        foreach (var url in new[] { $"/uses/{useId}/edit", $"/readings/{readingId}/edit", $"/entries/{entryId}/edit", $"/cars/{carId}/history" })
            Assert.That((await client.GetAsync(url)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound), url);
    }

    private static async Task<(int UseId, int ReadingId, int EntryId)> AddOneOfEach(ScrutineerAppFactory factory, int carId)
    {
        await using var ctx = factory.NewContext();
        var car = await ctx.Cars.Include(c => c.Items).SingleAsync(c => c.Id == carId);
        var use = new UseRecord
        {
            CarId = carId, UseTypeId = UseTypeIds.TrackDay, Date = new DateOnly(2027, 5, 20), Venue = "Snetterton",
            Intensity = Intensity.Typical, RecordedAtUtc = new DateTime(2027, 5, 20, 18, 0, 0, DateTimeKind.Utc),
        };
        var reading = new OdometerRecord { CarId = carId, Date = new DateOnly(2027, 5, 20), Miles = 12000 };
        var entry = new LogEntryRecord
        {
            Date = new DateOnly(2027, 5, 1), Outcome = LogOutcome.Done, RecordedAtUtc = new DateTime(2027, 5, 1, 9, 0, 0, DateTimeKind.Utc),
        };
        ctx.Uses.Add(use);
        ctx.Readings.Add(reading);
        car.Items.Single(i => i.Name == "Brake fluid").Entries.Add(entry);
        await ctx.SaveChangesAsync();
        return (use.Id, reading.Id, entry.Id);
    }

    [Test]
    public async Task Confirming_a_delete_after_the_car_changed_hands_is_404_and_keeps_the_use()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        var (useId, _, _) = await AddOneOfEach(factory, carId);
        using var client = factory.CreateClientFor(TestDatabase.UserA);
        var prepared = await FormPost.PrepareAsync(client, $"/uses/{useId}/edit?delete=1");
        await OwnershipArrangement.TransferCarAsync(factory, carId, TestDatabase.UserB);

        var response = await prepared.PostAsync("delete-use", new Dictionary<string, string>());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        await using var ctx = factory.NewContext();
        Assert.That(await ctx.Uses.AnyAsync(u => u.Id == useId), Is.True);
    }

    [Test]
    public async Task A_days_checks_fold_into_one_row_and_a_single_check_stays_as_it_is()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        await using (var ctx = factory.NewContext())
        {
            var items = await ctx.Items.Include(i => i.Entries).Where(i => i.CarId == carId).ToListAsync();
            void Check(string name, int day) => items.Single(i => i.Name == name).Entries.Add(new LogEntryRecord
            {
                Date = new DateOnly(2027, 5, day), Outcome = LogOutcome.Checked, RecordedAtUtc = new DateTime(2027, 5, day, 19, 0, 0, DateTimeKind.Utc),
            });
            Check("Brake pads (front)", 20);
            Check("Brake pads (rear)", 20);
            Check("Tyres", 20);
            Check("Tyres", 10);
            await ctx.SaveChangesAsync();
        }
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/cars/{carId}/history"));

        Assert.That(html, Does.Contain("Checked, fine (3)"));
        Assert.That(html, Does.Contain("Brake pads (front), Brake pads (rear), Tyres").Or.Contain("Tyres, Brake pads"));
        Assert.That(html.Split("<details class=\"row-group\"").Length - 1, Is.EqualTo(1), "the lone check on 10 May is not folded");
        Assert.That(html, Does.Contain("Tyres: checked, fine"));
    }
}
