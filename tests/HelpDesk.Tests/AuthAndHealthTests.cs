using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HelpDesk.Web.Data;
using HelpDesk.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace HelpDesk.Tests;

public class AuthAndHealthTests(TestWebApplicationFactory factory)
    : IClassFixture<TestWebApplicationFactory>
{
    [Fact]
    public async Task Health_ReturnsOk_WithVersionAndCommit()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Healthy", json.GetProperty("status").GetString());
        Assert.Equal("Connected", json.GetProperty("database").GetString());
        Assert.Equal("0.2.0-test", json.GetProperty("version").GetString());
        Assert.Equal("abc1234", json.GetProperty("commit").GetString());
    }

    [Fact]
    public async Task ProtectedDashboard_RedirectsToLogin_WhenAnonymous()
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync("/Dashboard");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Login_Succeeds_ForActiveUser_AndLogoutRevokesAccess()
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var loginGet = await client.GetAsync("/Account/Login");
        var loginHtml = await loginGet.Content.ReadAsStringAsync();
        var token = TestWebApplicationFactory.ExtractAntiforgeryToken(loginHtml);

        var postResponse = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Email"] = "marek.zielinski@example.local",
            ["Password"] = TestWebApplicationFactory.TestPassword
        }));

        Assert.Equal(HttpStatusCode.Redirect, postResponse.StatusCode);
        Assert.Equal("/Dashboard", postResponse.Headers.Location?.OriginalString);

        var dashResponse = await client.GetAsync("/Dashboard");
        Assert.Equal(HttpStatusCode.OK, dashResponse.StatusCode);
        var dashHtml = await dashResponse.Content.ReadAsStringAsync();
        Assert.Contains("Marek Zieliński", dashHtml);

        var logoutToken = TestWebApplicationFactory.ExtractAntiforgeryToken(dashHtml);
        var logoutResponse = await client.PostAsync("/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = logoutToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, logoutResponse.StatusCode);

        var afterLogout = await client.GetAsync("/Dashboard");
        Assert.Equal(HttpStatusCode.Redirect, afterLogout.StatusCode);
        Assert.Contains("/Account/Login", afterLogout.Headers.Location?.ToString());
    }

    [Theory]
    [InlineData("marek.zielinski@example.local", "ZleHaslo!123")]
    [InlineData("nieistnieje@example.local", "Test!Password123")]
    public async Task Login_ReturnsGenericError_ForInvalidCredentials(string email, string password)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var loginHtml = await client.GetStringAsync("/Account/Login");
        var token = TestWebApplicationFactory.ExtractAntiforgeryToken(loginHtml);

        var response = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Email"] = email,
            ["Password"] = password
        }));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("Nieprawidłowy adres e-mail lub hasło.", html);
    }

    [Fact]
    public async Task Login_IgnoresExternalReturnUrl()
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var loginHtml = await client.GetStringAsync("/Account/Login?returnUrl=https://evil.example/phish");
        var token = TestWebApplicationFactory.ExtractAntiforgeryToken(loginHtml);

        var response = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Email"] = "helpdesk@example.local",
            ["Password"] = TestWebApplicationFactory.TestPassword,
            ["ReturnUrl"] = "https://evil.example/phish"
        }));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Dashboard", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task DeactivatedUser_LosesAccessInExistingSession()
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        // Utwórz tymczasowe konto testowe
        const string tempEmail = "temp.inactive@example.local";
        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var tempUser = new ApplicationUser
            {
                UserName = tempEmail,
                Email = tempEmail,
                DisplayName = "Tymczasowy Użytkownik",
                IsActive = true
            };
            var created = await userManager.CreateAsync(tempUser, TestWebApplicationFactory.TestPassword);
            Assert.True(created.Succeeded);
            await userManager.AddToRoleAsync(tempUser, "Zgłaszający");
        }

        // Zaloguj
        var loginHtml = await client.GetStringAsync("/Account/Login");
        var token = TestWebApplicationFactory.ExtractAntiforgeryToken(loginHtml);
        var loginResp = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Email"] = tempEmail,
            ["Password"] = TestWebApplicationFactory.TestPassword
        }));
        Assert.Equal(HttpStatusCode.Redirect, loginResp.StatusCode);

        var okDash = await client.GetAsync("/Dashboard");
        Assert.Equal(HttpStatusCode.OK, okDash.StatusCode);

        // Dezaktywuj konto w bazie podczas trwającej sesji
        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByEmailAsync(tempEmail);
            Assert.NotNull(user);
            user!.IsActive = false;
            await userManager.UpdateAsync(user);
        }

        // Istniejąca sesja musi zostać natychmiast odrzucona (WF-02)
        var blockedDash = await client.GetAsync("/Dashboard");
        Assert.Equal(HttpStatusCode.Redirect, blockedDash.StatusCode);
        Assert.Contains("/Account/Login", blockedDash.Headers.Location?.ToString());
    }

    [Fact]
    public async Task DbInitializer_IsIdempotent()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("IdempotencyTest");

        var categoriesBefore = await db.Categories.CountAsync();
        var ticketsBefore = await db.Tickets.CountAsync();

        await DbInitializer.InitializeAsync(scope.ServiceProvider, config, logger);

        Assert.Equal(categoriesBefore, await db.Categories.CountAsync());
        Assert.Equal(ticketsBefore, await db.Tickets.CountAsync());
    }
}
