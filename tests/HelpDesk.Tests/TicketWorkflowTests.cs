using System.Net;
using System.Text.RegularExpressions;
using HelpDesk.Web.Data;
using HelpDesk.Web.Models;
using HelpDesk.Web.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HelpDesk.Tests;

public class TicketWorkflowTests(TestWebApplicationFactory factory)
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

    private async Task<string> EnsureSecondAgentAsync()
    {
        const string email = "agent2@example.local";
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                DisplayName = "Katarzyna Wiśniewska (Helpdesk)",
                IsActive = true
            };
            var res = await userManager.CreateAsync(user, TestWebApplicationFactory.TestPassword);
            Assert.True(res.Succeeded);
            await userManager.AddToRoleAsync(user, AppRoles.Agent);
        }

        return email;
    }

    private async Task<int> CreateFreshTicketAsync(string authorEmail, string title)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var author = await db.Users.FirstAsync(u => u.Email == authorEmail);
        var category = await db.Categories.FirstAsync(c => c.IsActive);

        var ticket = new Ticket
        {
            Title = title,
            Description = "Szczegółowy opis problemu testowego dłuższy niż dziesięć znaków.",
            CategoryId = category.Id,
            Priority = TicketPriority.Medium,
            Status = TicketStatus.New,
            CreatedById = author.Id,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();
        return ticket.Id;
    }

    private static string ExtractRowVersion(string html)
    {
        var match = Regex.Match(
            html,
            @"name=""rowVersion""[^>]*value=""([^""]+)""",
            RegexOptions.IgnoreCase);

        Assert.True(match.Success, "Nie znaleziono pola rowVersion w formularzu.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    [Fact]
    public async Task T08_ClaimTicket_ConcurrentSecondClaimFailsWithoutOverwritingFirstAgent()
    {
        var agent2Email = await EnsureSecondAgentAsync();
        var ticketId = await CreateFreshTicketAsync("marek.zielinski@example.local", "Test współbieżnego przejęcia T-08");

        var agent1Client = await CreateAuthenticatedClientAsync("helpdesk@example.local");
        var agent2Client = await CreateAuthenticatedClientAsync(agent2Email);

        // Obaj pracownicy pobierają szczegóły tej samej wolnej sprawy (ta sama wersja RowVersion)
        var html1 = await agent1Client.GetStringAsync($"/Tickets/Details/{ticketId}");
        var token1 = TestWebApplicationFactory.ExtractAntiforgeryToken(html1);
        var rowVersion1 = ExtractRowVersion(html1);

        var html2 = await agent2Client.GetStringAsync($"/Tickets/Details/{ticketId}");
        var token2 = TestWebApplicationFactory.ExtractAntiforgeryToken(html2);
        var rowVersion2 = ExtractRowVersion(html2);
        Assert.Equal(rowVersion1, rowVersion2);

        // Pierwsze przejęcie kończy się sukcesem
        var claim1 = await agent1Client.PostAsync($"/Tickets/Claim/{ticketId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token1,
            ["rowVersion"] = rowVersion1
        }));
        Assert.Equal(HttpStatusCode.Redirect, claim1.StatusCode);

        // Drugie przejęcie ze starą wersją nie nadpisuje opiekuna
        var claim2 = await agent2Client.PostAsync($"/Tickets/Claim/{ticketId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token2,
            ["rowVersion"] = rowVersion2
        }));
        Assert.Equal(HttpStatusCode.Redirect, claim2.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var agent1Id = await db.Users.Where(u => u.Email == "helpdesk@example.local").Select(u => u.Id).FirstAsync();
        var ticket = await db.Tickets.AsNoTracking().FirstAsync(t => t.Id == ticketId);

        Assert.Equal(TicketStatus.InProgress, ticket.Status);
        Assert.Equal(agent1Id, ticket.AssignedToId);
    }

    [Fact]
    public async Task T07_Comments_WorkForAuthorAndAgent_BlockForeignEmptyLongAndEscapeHtml()
    {
        var ticketId = await CreateFreshTicketAsync("marek.zielinski@example.local", "Test komentarzy T-07");

        var marekClient = await CreateAuthenticatedClientAsync("marek.zielinski@example.local");
        var annaClient = await CreateAuthenticatedClientAsync("anna.nowak@example.local");
        var agentClient = await CreateAuthenticatedClientAsync("helpdesk@example.local");

        // 1. Autor dodaje komentarz zawierający HTML — musi zostać zakodowany (WN-03)
        var marekHtml = await marekClient.GetStringAsync($"/Tickets/Details/{ticketId}");
        var marekToken = TestWebApplicationFactory.ExtractAntiforgeryToken(marekHtml);

        var okComment = await marekClient.PostAsync($"/Tickets/AddComment/{ticketId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = marekToken,
            ["commentBody"] = "Sprawdziłem kabel <img src=x onerror=alert(1)> bez zmian."
        }));
        Assert.Equal(HttpStatusCode.Redirect, okComment.StatusCode);

        var afterCommentHtml = await marekClient.GetStringAsync($"/Tickets/Details/{ticketId}");
        Assert.DoesNotContain("<img src=x onerror=alert(1)>", afterCommentHtml);
        Assert.Contains("&lt;img src=x onerror=alert(1)&gt;", afterCommentHtml);

        // 2. Pusty komentarz oraz komentarz > 2000 znaków są odrzucane
        var emptyToken = TestWebApplicationFactory.ExtractAntiforgeryToken(afterCommentHtml);
        var emptyResp = await marekClient.PostAsync($"/Tickets/AddComment/{ticketId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = emptyToken,
            ["commentBody"] = "    "
        }));
        Assert.Equal(HttpStatusCode.OK, emptyResp.StatusCode);

        var longResp = await marekClient.PostAsync($"/Tickets/AddComment/{ticketId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = emptyToken,
            ["commentBody"] = new string('A', 2001)
        }));
        Assert.Equal(HttpStatusCode.OK, longResp.StatusCode);

        // 3. Obcy zgłaszający nie może komentować cudzej sprawy (404)
        var annaAnyHtml = await annaClient.GetStringAsync("/Tickets/Create");
        var annaToken = TestWebApplicationFactory.ExtractAntiforgeryToken(annaAnyHtml);
        var foreignResp = await annaClient.PostAsync($"/Tickets/AddComment/{ticketId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = annaToken,
            ["commentBody"] = "Nieuprawniony komentarz"
        }));
        Assert.Equal(HttpStatusCode.NotFound, foreignResp.StatusCode);

        // 4. Pracownik helpdesku może komentować otwarte zgłoszenie
        var agentHtml = await agentClient.GetStringAsync($"/Tickets/Details/{ticketId}");
        var agentToken = TestWebApplicationFactory.ExtractAntiforgeryToken(agentHtml);
        var agentComment = await agentClient.PostAsync($"/Tickets/AddComment/{ticketId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = agentToken,
            ["commentBody"] = "Zaczynam diagnostykę z poziomu helpdesku."
        }));
        Assert.Equal(HttpStatusCode.Redirect, agentComment.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var count = await db.Comments.CountAsync(c => c.TicketId == ticketId);
        Assert.Equal(2, count);
    }

    [Fact]
    public async Task T09_Resolve_BlocksDirectNewToResolved_OtherAgent_ShortText_AndClosesComments()
    {
        var agent2Email = await EnsureSecondAgentAsync();
        var ticketId = await CreateFreshTicketAsync("marek.zielinski@example.local", "Test rozwiązania T-09");

        var agent1Client = await CreateAuthenticatedClientAsync("helpdesk@example.local");
        var agent2Client = await CreateAuthenticatedClientAsync(agent2Email);
        var marekClient = await CreateAuthenticatedClientAsync("marek.zielinski@example.local");

        var initialHtml = await agent1Client.GetStringAsync($"/Tickets/Details/{ticketId}");
        var token1 = TestWebApplicationFactory.ExtractAntiforgeryToken(initialHtml);
        var rvNew = ExtractRowVersion(initialHtml);

        // 1. Próba pominięcia przejęcia (Nowe → Rozwiązane) zostaje odrzucona (WF-11)
        var directResolve = await agent1Client.PostAsync($"/Tickets/Resolve/{ticketId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token1,
            ["rowVersion"] = rvNew,
            ["resolution"] = "Próba rozwiązania bez uprzedniego przejęcia zgłoszenia."
        }));
        Assert.Equal(HttpStatusCode.Redirect, directResolve.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var t = await db.Tickets.AsNoTracking().FirstAsync(x => x.Id == ticketId);
            Assert.Equal(TicketStatus.New, t.Status);
            Assert.Null(t.Resolution);
        }

        // 2. Agent 1 przejmuje zgłoszenie
        var claimResp = await agent1Client.PostAsync($"/Tickets/Claim/{ticketId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token1,
            ["rowVersion"] = rvNew
        }));
        Assert.Equal(HttpStatusCode.Redirect, claimResp.StatusCode);

        var inProgressHtml = await agent1Client.GetStringAsync($"/Tickets/Details/{ticketId}");
        var rvInProgress = ExtractRowVersion(inProgressHtml);
        var token1InProgress = TestWebApplicationFactory.ExtractAntiforgeryToken(inProgressHtml);

        // 3. Inny pracownik (Agent 2) nie może rozwiązać sprawy przypisanej do Agenta 1 (WF-10)
        var agent2Html = await agent2Client.GetStringAsync($"/Tickets/Details/{ticketId}");
        var token2 = TestWebApplicationFactory.ExtractAntiforgeryToken(agent2Html);
        var otherAgentResolve = await agent2Client.PostAsync($"/Tickets/Resolve/{ticketId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token2,
            ["rowVersion"] = rvInProgress,
            ["resolution"] = "Obcy pracownik próbuje zamknąć cudze zgłoszenie."
        }));
        Assert.Equal(HttpStatusCode.Redirect, otherAgentResolve.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var t = await db.Tickets.AsNoTracking().FirstAsync(x => x.Id == ticketId);
            Assert.Equal(TicketStatus.InProgress, t.Status);
            Assert.Null(t.Resolution);
        }

        // 4. Zbyt krótki opis rozwiązania zostaje odrzucony
        var shortResolve = await agent1Client.PostAsync($"/Tickets/Resolve/{ticketId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token1InProgress,
            ["rowVersion"] = rvInProgress,
            ["resolution"] = "Ok"
        }));
        Assert.Equal(HttpStatusCode.OK, shortResolve.StatusCode);

        // 5. Poprawne rozwiązanie przez przypisanego opiekuna zamyka sprawę
        var validResolve = await agent1Client.PostAsync($"/Tickets/Resolve/{ticketId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token1InProgress,
            ["rowVersion"] = rvInProgress,
            ["resolution"] = "Zrestartowano usługę bufora wydruku i potwierdzono poprawny wydruk testowy."
        }));
        Assert.Equal(HttpStatusCode.Redirect, validResolve.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var t = await db.Tickets.AsNoTracking().FirstAsync(x => x.Id == ticketId);
            Assert.Equal(TicketStatus.Resolved, t.Status);
            Assert.NotNull(t.ResolvedAt);
            Assert.Contains("bufora wydruku", t.Resolution);
        }

        // 6. Po rozwiązaniu nie można dodać kolejnego komentarza (PU-05 / PU-06)
        var marekCreateHtml = await marekClient.GetStringAsync("/Tickets/Create");
        var marekToken = TestWebApplicationFactory.ExtractAntiforgeryToken(marekCreateHtml);
        var closedComment = await marekClient.PostAsync($"/Tickets/AddComment/{ticketId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = marekToken,
            ["commentBody"] = "Próba komentarza po zamknięciu."
        }));
        Assert.Equal(HttpStatusCode.Redirect, closedComment.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.Equal(0, await db.Comments.CountAsync(c => c.TicketId == ticketId));
        }
    }

    [Fact]
    public async Task WF11_Requester_CannotClaimOrResolveTickets()
    {
        var ticketId = await CreateFreshTicketAsync("marek.zielinski@example.local", "Test blokady roli zgłaszającego");
        var marekClient = await CreateAuthenticatedClientAsync("marek.zielinski@example.local");

        var html = await marekClient.GetStringAsync($"/Tickets/Details/{ticketId}");
        var token = TestWebApplicationFactory.ExtractAntiforgeryToken(html);

        var claimResp = await marekClient.PostAsync($"/Tickets/Claim/{ticketId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["rowVersion"] = Convert.ToBase64String(Guid.NewGuid().ToByteArray())
        }));
        Assert.Equal(HttpStatusCode.Redirect, claimResp.StatusCode);
        Assert.Contains("/Account/AccessDenied", claimResp.Headers.Location?.ToString());

        var resolveResp = await marekClient.PostAsync($"/Tickets/Resolve/{ticketId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["rowVersion"] = Convert.ToBase64String(Guid.NewGuid().ToByteArray()),
            ["resolution"] = "Zgłaszający próbuje samodzielnie rozwiązać sprawę."
        }));
        Assert.Equal(HttpStatusCode.Redirect, resolveResp.StatusCode);
        Assert.Contains("/Account/AccessDenied", resolveResp.Headers.Location?.ToString());
    }
}
