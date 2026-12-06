using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Scrutineer.Web.Tests.Infrastructure;

namespace Scrutineer.Web.Tests.Pages;

public class GoogleSignInTests
{
    [Test]
    public async Task Sign_in_page_offers_no_other_service_when_none_is_set_up()
    {
        using var factory = new ScrutineerAppFactory();
        using var client = factory.CreateClientFor(null);

        var page = await client.GetStringAsync("/Account/Login");

        Assert.That(page, Does.Not.Contain("external authentication"));
        Assert.That(page, Does.Not.Contain("Continue with"));
    }

    [Test]
    public async Task Sign_in_page_offers_Google_when_it_is_set_up()
    {
        using var factory = new ScrutineerAppFactory();
        using var google = WithGoogle(factory);
        using var client = google.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        Assert.That(await client.GetStringAsync("/Account/Login"), Does.Contain("Continue with Google"));
    }

    [Test]
    public async Task Register_page_offers_Google_when_it_is_set_up()
    {
        using var factory = new ScrutineerAppFactory();
        using var google = WithGoogle(factory, registrationOpen: true);
        using var client = google.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        Assert.That(await client.GetStringAsync("/Account/Register"), Does.Contain("Continue with Google"));
    }

    [Test]
    public async Task Google_needs_both_the_client_id_and_the_secret()
    {
        using var factory = new ScrutineerAppFactory();
        using var idOnly = factory.WithWebHostBuilder(b => b.UseSetting("Authentication:Google:ClientId", "test-client-id"));
        using var client = idOnly.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        Assert.That(await client.GetStringAsync("/Account/Login"), Does.Not.Contain("Continue with Google"));
    }

    [Test]
    public async Task Choosing_Google_sends_the_browser_to_Google()
    {
        using var factory = new ScrutineerAppFactory();
        using var google = WithGoogle(factory);
        using var client = google.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var form = await FormPost.PrepareAsync(client, "/Account/Login");
        var response = await client.PostAsync("/Account/PerformExternalLogin", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["provider"] = "Google",
            ["ReturnUrl"] = "/",
            ["__RequestVerificationToken"] = form.Token,
        }));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location?.Host, Is.EqualTo("accounts.google.com"));
    }

    private static WebApplicationFactory<Program> WithGoogle(ScrutineerAppFactory factory, bool registrationOpen = false)
        => factory.WithWebHostBuilder(b => b
            .UseSetting("Authentication:Google:ClientId", "test-client-id")
            .UseSetting("Authentication:Google:ClientSecret", "test-client-secret")
            .UseSetting("Scrutineer:Registration:Open", registrationOpen.ToString()));
}
