using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Scrutineer.Web.Data;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Pages;

public class AccountProtectionTests
{
    private const string IdentityCookie = ".AspNetCore.Identity.Application";
    private const string Email = "owner@example.com";
    private const string Password = "Correct1Horse";

    [Test]
    public async Task Eleventh_sign_in_post_in_a_minute_is_refused()
    {
        using var factory = new ScrutineerAppFactory();
        using var client = factory.CreateClientFor(null);

        for (var i = 1; i <= 10; i++)
        {
            var response = await PostSignInAsync(client, "Wrong1Password");
            Assert.That(response.StatusCode, Is.Not.EqualTo(HttpStatusCode.TooManyRequests), $"post {i}");
        }

        var eleventh = await PostSignInAsync(client, "Wrong1Password");
        Assert.That(eleventh.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
    }

    [Test]
    public async Task Registration_is_closed_by_default()
    {
        using var factory = new ScrutineerAppFactory();
        using var client = factory.CreateClientFor(null);

        var page = await client.GetStringAsync("/Account/Register");
        Assert.That(page, Does.Contain("Registration is closed."));

        await client.PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["_handler"] = "register",
            ["Input.Email"] = "new@example.com",
            ["Input.Password"] = Password,
            ["Input.ConfirmPassword"] = Password,
        }));

        await using var ctx = factory.NewContext();
        Assert.That(ctx.Users.Any(u => u.Email == "new@example.com"), Is.False);
    }

    [Test]
    public async Task Sign_in_page_hides_the_register_link_while_registration_is_closed()
    {
        using var factory = new ScrutineerAppFactory();
        using var client = factory.CreateClientFor(null);

        Assert.That(await client.GetStringAsync("/Account/Login"), Does.Not.Contain("Register as a new user"));
    }

    [Test]
    public async Task Sign_in_page_offers_the_register_link_once_registration_is_open()
    {
        using var factory = new ScrutineerAppFactory();
        using var open = factory.WithWebHostBuilder(b => b.UseSetting("Scrutineer:Registration:Open", "true"));
        using var client = open.CreateClient();

        Assert.That(await client.GetStringAsync("/Account/Login"), Does.Contain("Register as a new user"));
    }

    [Test]
    public async Task Five_wrong_passwords_lock_the_account()
    {
        using var factory = new ScrutineerAppFactory();
        await SeedUserAsync(factory);
        using var client = factory.CreateClientFor(null);

        for (var i = 0; i < 5; i++)
            await PostSignInAsync(client, "Wrong1Password");

        var response = await PostSignInAsync(client, Password);

        var cookies = response.Headers.TryGetValues("Set-Cookie", out var values) ? values : [];
        Assert.That(cookies.Any(c => c.StartsWith(IdentityCookie)), Is.False);

        await using var ctx = factory.NewContext();
        var user = ctx.Users.Single(u => u.Email == Email);
        Assert.That(user.LockoutEnd, Is.GreaterThan(TimeProvider.System.GetUtcNow()));
    }

    private static Task<HttpResponseMessage> PostSignInAsync(HttpClient client, string password)
        => FormPost.PostAsync(client, "/Account/Login", "login", new Dictionary<string, string>
        {
            ["Input.Email"] = Email,
            ["Input.Password"] = password,
        });

    private static async Task SeedUserAsync(ScrutineerAppFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var result = await users.CreateAsync(new ApplicationUser { UserName = Email, Email = Email, LockoutEnabled = true }, Password);
        Assert.That(result.Succeeded, Is.True, string.Join(";", result.Errors.Select(e => e.Description)));
    }
}
