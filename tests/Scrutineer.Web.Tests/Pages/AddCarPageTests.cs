using System.Net;
using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Pages;

public class AddCarPageTests
{
    [Test]
    public async Task Adding_a_car_goes_to_setup()
    {
        using var factory = new ScrutineerAppFactory();
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var response = await FormPost.PostAsync(client, "/cars/add", "add-car",
            new Dictionary<string, string> { ["Input.Name"] = "Elise" });

        await using var ctx = factory.NewContext();
        var car = await ctx.Cars.Include(c => c.Items).SingleAsync();
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location!.AbsolutePath, Is.EqualTo($"/cars/{car.Id}/setup"));
        Assert.That(car.Items, Has.Count.EqualTo(11));
    }

    [Test]
    public async Task Blank_name_shows_the_message()
    {
        using var factory = new ScrutineerAppFactory();
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var response = await FormPost.PostAsync(client, "/cars/add", "add-car",
            new Dictionary<string, string> { ["Input.Name"] = "" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()), Does.Contain("Give the car a name."));
    }

    [Test]
    public async Task Setup_saves_starting_points_and_returns_to_the_car()
    {
        using var factory = new ScrutineerAppFactory();
        var carId = await factory.AddTemplateCarAsync(TestDatabase.UserA);
        int itemId;
        await using (var ctx = factory.NewContext())
            itemId = await ctx.Items.Where(i => i.CarId == carId).OrderBy(i => i.SortOrder).Select(i => i.Id).FirstAsync();
        using var client = factory.CreateClientFor(TestDatabase.UserA);

        var response = await FormPost.PostAsync(client, $"/cars/{carId}/setup", "setup",
            new Dictionary<string, string>
            {
                ["Input.Items[0].ItemId"] = itemId.ToString(),
                ["Input.Items[0].LastDone"] = "2027-05-01",
            });

        await using var check = factory.NewContext();
        Assert.That(response.Headers.Location!.AbsolutePath, Is.EqualTo($"/cars/{carId}"));
        Assert.That(await check.Entries.CountAsync(e => e.ServiceItemId == itemId), Is.EqualTo(1));
    }
}
