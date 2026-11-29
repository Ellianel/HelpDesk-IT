using System.Net;
using HelpDesk.Web.Data;
using HelpDesk.Web.Models;
using HelpDesk.Web.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HelpDesk.Tests;

public class UsersAndPasswordTests(TestWebApplicationFactory factory)
    : IClassFixture<TestWebApplicationFactory>
{
    private async Task<HttpClient> CreateAuthenticatedClientAsync(string email, string? password = null)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var loginHtml = await client.GetStringAsync("/Account/Login");
        var token = TestWebApplicationFactory.ExtractAntiforgeryToken(loginHtml);

        var resp = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Email"] = email,
            ["Password"] = password ?? TestWebApplicationFactory.TestPassword
        }));

        Assert.Equal(HttpStatusCode.Redirect, resp.StatusCode);
        return client;
    }

    [Fact]
    public async Task T02_Admin_ManagesUsers_EnforcesLastAdmin_OpenTicketsGuardian_DuplicateEmail_AndHidesHashes()
    {
        // Zwykły zgłaszający nie ma dostępu do /Users
        var reqClient = await CreateAuthenticatedClientAsync("marek.zielinski@example.local");
        var denied = await reqClient.GetAsync("/Users");
        Assert.Equal(HttpStatusCode.Redirect, denied.StatusCode);
        Assert.Contains("/Account/AccessDenied", denied.Headers.Location?.ToString());

        var adminClient = await CreateAuthenticatedClientAsync(TestWebApplicationFactory.AdminEmail);

        // Lista użytkowników nie pokazuje haseł ani ich skrótów (WF-03)
        var listHtml = await adminClient.GetStringAsync("/Users");
        Assert.Contains("Administrator systemu", listHtml);
        Assert.DoesNotContain("AQAAAA", listHtml);
        Assert.DoesNotContain("PasswordHash", listHtml);

        // Tworzenie nowego konta
        var createHtml = await adminClient.GetStringAsync("/Users/Create");
        var createToken = TestWebApplicationFactory.ExtractAntiforgeryToken(createHtml);
        var newEmail = $"nowy.{Guid.NewGuid():N}@example.local";

        var createResp = await adminClient.PostAsync("/Users/Create", new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("__RequestVerificationToken", createToken),
            new KeyValuePair<string, string>("DisplayName", "Tomasz Nowicki"),
            new KeyValuePair<string, string>("Email", newEmail),
            new KeyValuePair<string, string>("InitialPassword", "Start!Pass123"),
            new KeyValuePair<string, string>("IsActive", "true"),
            new KeyValuePair<string, string>("SelectedRoles", AppRoles.Requester)
        }));
        Assert.Equal(HttpStatusCode.Redirect, createResp.StatusCode);

        // Duplikat e-maila jest odrzucany
        var dupHtmlPage = await adminClient.GetStringAsync("/Users/Create");
        var dupToken = TestWebApplicationFactory.ExtractAntiforgeryToken(dupHtmlPage);
        var dupResp = await adminClient.PostAsync("/Users/Create", new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("__RequestVerificationToken", dupToken),
            new KeyValuePair<string, string>("DisplayName", "Duplikat"),
            new KeyValuePair<string, string>("Email", newEmail),
            new KeyValuePair<string, string>("InitialPassword", "Start!Pass123"),
            new KeyValuePair<string, string>("IsActive", "true"),
            new KeyValuePair<string, string>("SelectedRoles", AppRoles.Requester)
        }));
        Assert.Equal(HttpStatusCode.OK, dupResp.StatusCode);
        Assert.Contains("już istnieje", await dupResp.Content.ReadAsStringAsync());

        string adminId;
        string agentId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            adminId = await db.Users.Where(u => u.Email == TestWebApplicationFactory.AdminEmail).Select(u => u.Id).FirstAsync();
            agentId = await db.Users.Where(u => u.Email == "helpdesk@example.local").Select(u => u.Id).FirstAsync();
        }

        // Ochrona ostatniego aktywnego administratora (WF-02)
        var editAdminHtml = await adminClient.GetStringAsync($"/Users/Edit/{adminId}");
        var editAdminToken = TestWebApplicationFactory.ExtractAntiforgeryToken(editAdminHtml);

        var deactivateLastAdmin = await adminClient.PostAsync($"/Users/Edit/{adminId}", new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("__RequestVerificationToken", editAdminToken),
            new KeyValuePair<string, string>("Id", adminId),
            new KeyValuePair<string, string>("DisplayName", "Administrator systemu"),
            new KeyValuePair<string, string>("IsActive", "false"),
            new KeyValuePair<string, string>("SelectedRoles", AppRoles.Admin)
        }));
        Assert.Equal(HttpStatusCode.OK, deactivateLastAdmin.StatusCode);
        Assert.Contains("ostatniego aktywnego administratora", await deactivateLastAdmin.Content.ReadAsStringAsync());

        // Ochrona opiekuna z nierozwiązanym zgłoszeniem (sekcja 3.1 / PU-07)
        var editAgentHtml = await adminClient.GetStringAsync($"/Users/Edit/{agentId}");
        var editAgentToken = TestWebApplicationFactory.ExtractAntiforgeryToken(editAgentHtml);

        var removeAgentRole = await adminClient.PostAsync($"/Users/Edit/{agentId}", new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("__RequestVerificationToken", editAgentToken),
            new KeyValuePair<string, string>("Id", agentId),
            new KeyValuePair<string, string>("DisplayName", "Jan Kowalski (Helpdesk)"),
            new KeyValuePair<string, string>("IsActive", "true"),
            new KeyValuePair<string, string>("SelectedRoles", AppRoles.Requester)
        }));
        Assert.Equal(HttpStatusCode.OK, removeAgentRole.StatusCode);
        Assert.Contains("nierozwiązane przypisane zgłoszenia", await removeAgentRole.Content.ReadAsStringAsync());

        // Sprawdź, że baza zachowała aktywność admina i rolę pracownika
        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var admin = await userManager.FindByIdAsync(adminId);
            var agent = await userManager.FindByIdAsync(agentId);
            Assert.True(admin!.IsActive);
            Assert.True(await userManager.IsInRoleAsync(agent!, AppRoles.Agent));
        }
    }

    [Fact]
    public async Task T03_User_CanChangeOwnPassword_AndInvalidAttemptsKeepOldPassword()
    {
        const string email = "password.change@example.local";
        const string initialPwd = "Old!Password123";
        const string newPwd = "New!StrongPass456";

        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                DisplayName = "Test Zmiany Hasła",
                IsActive = true
            };
            var res = await userManager.CreateAsync(user, initialPwd);
            Assert.True(res.Succeeded);
            await userManager.AddToRoleAsync(user, AppRoles.Requester);
        }

        var client = await CreateAuthenticatedClientAsync(email, initialPwd);

        // 1. Błędne obecne hasło nie zmienia hasła
        var manageHtml = await client.GetStringAsync("/Account/Manage");
        var token = TestWebApplicationFactory.ExtractAntiforgeryToken(manageHtml);

        var badCurrent = await client.PostAsync("/Account/Manage", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["CurrentPassword"] = "Zle!Haslo999",
            ["NewPassword"] = newPwd,
            ["ConfirmNewPassword"] = newPwd
        }));
        Assert.Equal(HttpStatusCode.OK, badCurrent.StatusCode);
        Assert.Contains("nieprawidłowe", await badCurrent.Content.ReadAsStringAsync());

        // 2. Poprawna zmiana hasła
        var okChange = await client.PostAsync("/Account/Manage", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["CurrentPassword"] = initialPwd,
            ["NewPassword"] = newPwd,
            ["ConfirmNewPassword"] = newPwd
        }));
        Assert.Equal(HttpStatusCode.Redirect, okChange.StatusCode);

        // 3. Logowanie nowym hasłem działa, a starym już nie
        var freshClient = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var loginHtml = await freshClient.GetStringAsync("/Account/Login");
        var loginToken = TestWebApplicationFactory.ExtractAntiforgeryToken(loginHtml);

        var oldLogin = await freshClient.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = loginToken,
            ["Email"] = email,
            ["Password"] = initialPwd
        }));
        Assert.Equal(HttpStatusCode.OK, oldLogin.StatusCode);
        Assert.Contains("Nieprawidłowy adres e-mail lub hasło.", await oldLogin.Content.ReadAsStringAsync());

        var newLogin = await freshClient.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = loginToken,
            ["Email"] = email,
            ["Password"] = newPwd
        }));
        Assert.Equal(HttpStatusCode.Redirect, newLogin.StatusCode);
    }

    [Fact]
    public async Task T14_PostWithoutAntiforgeryToken_IsRejectedWith400()
    {
        var client = await CreateAuthenticatedClientAsync("marek.zielinski@example.local");

        var resp = await client.PostAsync("/Tickets/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Title"] = "Żądanie bez tokena CSRF",
            ["Description"] = "Opis problemu dłuższy niż dziesięć znaków bez tokena.",
            ["CategoryId"] = "1",
            ["Priority"] = ((int)TicketPriority.Medium).ToString()
        }));

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }
}
