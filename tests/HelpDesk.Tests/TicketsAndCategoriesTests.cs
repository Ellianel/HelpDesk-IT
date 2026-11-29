using System.Net;
using HelpDesk.Web.Data;
using HelpDesk.Web.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HelpDesk.Tests;

public class TicketsAndCategoriesTests(TestWebApplicationFactory factory)
    : IClassFixture<TestWebApplicationFactory>
{
    private async Task<HttpClient> CreateAuthenticatedClientAsync(string email)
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
            ["Password"] = TestWebApplicationFactory.TestPassword
        }));

        Assert.Equal(HttpStatusCode.Redirect, resp.StatusCode);
        return client;
    }

    [Fact]
    public async Task Requester_CanCreateTicket_IgnoringSpoofedFields_AndEscapingHtml()
    {
        var client = await CreateAuthenticatedClientAsync("marek.zielinski@example.local");

        var createHtml = await client.GetStringAsync("/Tickets/Create");
        var token = TestWebApplicationFactory.ExtractAntiforgeryToken(createHtml);

        int activeCategoryId;
        string marekId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            activeCategoryId = await db.Categories.Where(c => c.IsActive).Select(c => c.Id).FirstAsync();
            marekId = await db.Users.Where(u => u.Email == "marek.zielinski@example.local").Select(u => u.Id).FirstAsync();
        }

        // WF-11: Próba podmiany autora, opiekuna i statusu w żądaniu POST
        var postResp = await client.PostAsync("/Tickets/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Title"] = "Testowe zgłoszenie bez XSS",
            ["Description"] = "Opis zawiera znacznik <script>alert('xss')</script> jako zwykły tekst.",
            ["CategoryId"] = activeCategoryId.ToString(),
            ["Priority"] = ((int)TicketPriority.High).ToString(),
            ["CreatedById"] = "podrobiony-autor",
            ["AssignedToId"] = "podrobiony-opiekun",
            ["Status"] = ((int)TicketStatus.Resolved).ToString()
        }));

        Assert.Equal(HttpStatusCode.Redirect, postResp.StatusCode);
        var detailsUrl = postResp.Headers.Location?.OriginalString;
        Assert.NotNull(detailsUrl);
        Assert.StartsWith("/Tickets/Details/", detailsUrl);

        var ticketId = int.Parse(detailsUrl!.Split('/').Last());

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var saved = await db.Tickets.AsNoTracking().FirstAsync(t => t.Id == ticketId);
            Assert.Equal(marekId, saved.CreatedById);
            Assert.Null(saved.AssignedToId);
            Assert.Equal(TicketStatus.New, saved.Status);
        }

        // WN-03: Opis HTML musi być zakodowany (brak raw <script>)
        var detailsHtml = await client.GetStringAsync(detailsUrl);
        Assert.Contains("Testowe zgłoszenie bez XSS", detailsHtml);
        Assert.DoesNotContain("<script>alert('xss')</script>", detailsHtml);
        Assert.Contains("&lt;script&gt;", detailsHtml);
    }

    [Fact]
    public async Task Requester_IsIsolatedFromOtherUsersTickets_ListFiltersAndDetailsReturn404()
    {
        var annaClient = await CreateAuthenticatedClientAsync("anna.nowak@example.local");

        int marekTicketId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            marekTicketId = await db.Tickets
                .Where(t => t.CreatedBy.Email == "marek.zielinski@example.local")
                .Select(t => t.Id)
                .FirstAsync();
        }

        // T-05: Lista Anny nie zawiera sprawy Marka
        var listHtml = await annaClient.GetStringAsync("/Tickets");
        Assert.Contains("drukarką sieciową", listHtml);
        Assert.DoesNotContain("Błąd logowania do VPN", listHtml);

        // Filtry/wyszukiwanie nie omijają uprawnień (WF-06)
        var searchHtml = await annaClient.GetStringAsync("/Tickets?q=VPN");
        Assert.DoesNotContain("Błąd logowania do VPN", searchHtml);
        Assert.Contains("Brak zgłoszeń do wyświetlenia", searchHtml);

        // Bezpośrednie żądanie cudzego ID zwraca 404 bez ujawniania danych (PU-03 / WF-07)
        var foreignDetails = await annaClient.GetAsync($"/Tickets/Details/{marekTicketId}");
        Assert.Equal(HttpStatusCode.NotFound, foreignDetails.StatusCode);
    }

    [Fact]
    public async Task Agent_SeesAllTickets_AndCanSearchByNumberAndStatus()
    {
        var agentClient = await CreateAuthenticatedClientAsync("helpdesk@example.local");

        var listHtml = await agentClient.GetStringAsync("/Tickets");
        Assert.Contains("drukarką sieciową", listHtml);
        Assert.Contains("Błąd logowania do VPN", listHtml);

        var filteredHtml = await agentClient.GetStringAsync($"/Tickets?status={(int)TicketStatus.Resolved}");
        Assert.Contains("DBeaver", filteredHtml);
        Assert.DoesNotContain("Błąd logowania do VPN", filteredHtml);
    }

    [Fact]
    public async Task PureAdmin_CannotReadTickets_AndCanManageCategoriesWithDeactivationRule()
    {
        var adminClient = await CreateAuthenticatedClientAsync(TestWebApplicationFactory.AdminEmail);

        // Sekcja 2.4: Sama rola Administrator nie daje dostępu do zgłoszeń
        var ticketsResp = await adminClient.GetAsync("/Tickets");
        Assert.Equal(HttpStatusCode.Redirect, ticketsResp.StatusCode);
        Assert.Contains("/Account/AccessDenied", ticketsResp.Headers.Location?.ToString());

        // T-10: Dodanie nowej kategorii
        var catHtml = await adminClient.GetStringAsync("/Categories");
        var createToken = TestWebApplicationFactory.ExtractAntiforgeryToken(catHtml);

        var uniqueName = $"Poczta M365 {Guid.NewGuid():N}"[..24];
        var addResp = await adminClient.PostAsync("/Categories/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = createToken,
            ["NewCategory.Name"] = uniqueName
        }));
        Assert.Equal(HttpStatusCode.Redirect, addResp.StatusCode);

        // Duplikat po normalizacji wielkości liter i spacji zostaje odrzucony
        catHtml = await adminClient.GetStringAsync("/Categories");
        var dupToken = TestWebApplicationFactory.ExtractAntiforgeryToken(catHtml);
        var dupResp = await adminClient.PostAsync("/Categories/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = dupToken,
            ["NewCategory.Name"] = $"  {uniqueName.ToLowerInvariant()}  "
        }));
        Assert.Equal(HttpStatusCode.OK, dupResp.StatusCode);
        var dupHtml = await dupResp.Content.ReadAsStringAsync();
        Assert.Contains("już istnieje", dupHtml);

        // Dezaktywacja kategorii
        int createdCategoryId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            createdCategoryId = await db.Categories
                .Where(c => c.NormalizedName == Category.Normalize(uniqueName))
                .Select(c => c.Id)
                .FirstAsync();
        }

        catHtml = await adminClient.GetStringAsync("/Categories");
        var toggleToken = TestWebApplicationFactory.ExtractAntiforgeryToken(catHtml);
        var toggleResp = await adminClient.PostAsync($"/Categories/ToggleActive/{createdCategoryId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = toggleToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, toggleResp.StatusCode);

        // Zgłaszający nie może utworzyć zgłoszenia z nieaktywną kategorią (WF-12)
        var reqClient = await CreateAuthenticatedClientAsync("marek.zielinski@example.local");
        var reqCreateHtml = await reqClient.GetStringAsync("/Tickets/Create");
        Assert.DoesNotContain(uniqueName, reqCreateHtml);

        var reqToken = TestWebApplicationFactory.ExtractAntiforgeryToken(reqCreateHtml);
        var invalidCatResp = await reqClient.PostAsync("/Tickets/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = reqToken,
            ["Title"] = "Próba użycia nieaktywnej kategorii",
            ["Description"] = "Opis dłuższy niż dziesięć znaków dla testu walidacji kategorii.",
            ["CategoryId"] = createdCategoryId.ToString(),
            ["Priority"] = ((int)TicketPriority.Medium).ToString()
        }));

        Assert.Equal(HttpStatusCode.OK, invalidCatResp.StatusCode);
        var invalidCatHtml = await invalidCatResp.Content.ReadAsStringAsync();
        Assert.Contains("nieaktywna", invalidCatHtml);
    }
}
