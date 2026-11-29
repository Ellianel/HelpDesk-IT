using HelpDesk.Web.Models;
using HelpDesk.Web.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Web.Data;

public static class DbInitializer
{
    private static readonly string[] DefaultCategories =
    [
        "Sprzęt",
        "Sieć i VPN",
        "Oprogramowanie",
        "Konta i dostępy"
    ];

    public static async Task InitializeAsync(
        IServiceProvider serviceProvider,
        IConfiguration configuration,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        var db = serviceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        if (configuration.GetValue<bool>("Database:AutoMigrate") && db.Database.IsRelational())
        {
            logger.LogInformation("Wykonywanie automatycznej migracji bazy danych.");
            await db.Database.MigrateAsync(cancellationToken);
        }

        // 1. Role (idempotentne)
        foreach (var roleName in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(roleName));
                if (!result.Succeeded)
                {
                    logger.LogWarning("Nie udało się utworzyć roli {RoleName}.", roleName);
                }
            }
        }

        // 2. Kategorie domyślne (idempotentne po NormalizedName)
        foreach (var categoryName in DefaultCategories)
        {
            var normalized = Category.Normalize(categoryName);
            var exists = await db.Categories.AnyAsync(c => c.NormalizedName == normalized, cancellationToken);
            if (!exists)
            {
                db.Categories.Add(new Category
                {
                    Name = categoryName,
                    NormalizedName = normalized,
                    IsActive = true
                });
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        // 3. Konto pierwszego administratora (hasło wyłącznie z user-secrets lub zmiennych środowiskowych — WF-15)
        var adminEmail = configuration["Seed:AdminEmail"];
        var adminPassword = configuration["Seed:AdminPassword"];

        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
        {
            await EnsureUserAsync(
                userManager,
                adminEmail,
                configuration["Seed:AdminDisplayName"] ?? "Administrator systemu",
                adminPassword,
                [AppRoles.Admin],
                logger);
        }

        // 4. Opcjonalne dane demonstracyjne (fikcyjne konta i zgłoszenia)
        var includeDemoData = configuration.GetValue<bool>("Seed:IncludeDemoData");
        var demoPassword = configuration["Seed:DemoPassword"];

        if (includeDemoData && !string.IsNullOrWhiteSpace(demoPassword))
        {
            var agent = await EnsureUserAsync(
                userManager,
                "helpdesk@example.local",
                "Jan Kowalski (Helpdesk)",
                demoPassword,
                [AppRoles.Agent, AppRoles.Requester],
                logger);

            var requester1 = await EnsureUserAsync(
                userManager,
                "marek.zielinski@example.local",
                "Marek Zieliński",
                demoPassword,
                [AppRoles.Requester],
                logger);

            var requester2 = await EnsureUserAsync(
                userManager,
                "anna.nowak@example.local",
                "Anna Nowak",
                demoPassword,
                [AppRoles.Requester],
                logger);

            if (agent is not null && requester1 is not null && requester2 is not null
                && !await db.Tickets.AnyAsync(cancellationToken))
            {
                var hardware = await db.Categories.FirstAsync(
                    c => c.NormalizedName == Category.Normalize("Sprzęt"), cancellationToken);
                var network = await db.Categories.FirstAsync(
                    c => c.NormalizedName == Category.Normalize("Sieć i VPN"), cancellationToken);
                var software = await db.Categories.FirstAsync(
                    c => c.NormalizedName == Category.Normalize("Oprogramowanie"), cancellationToken);

                var now = DateTimeOffset.UtcNow;

                var t1 = new Ticket
                {
                    Title = "Brak połączenia z drukarką sieciową w księgowości",
                    Description = "Od rana drukarka HP LaserJet wyświetla stan Offline na wszystkich stanowiskach w pokoju 12.",
                    CategoryId = hardware.Id,
                    Priority = TicketPriority.High,
                    Status = TicketStatus.New,
                    CreatedById = requester2.Id,
                    CreatedAt = now.AddHours(-3),
                    UpdatedAt = now.AddHours(-3)
                };

                var t2 = new Ticket
                {
                    Title = "Błąd logowania do VPN z laptopa służbowego",
                    Description = "Po aktualizacji systemu klient VPN zgłasza błąd certyfikatu podczas łączenia z domu.",
                    CategoryId = network.Id,
                    Priority = TicketPriority.Medium,
                    Status = TicketStatus.InProgress,
                    CreatedById = requester1.Id,
                    AssignedToId = agent.Id,
                    CreatedAt = now.AddHours(-6),
                    UpdatedAt = now.AddHours(-4)
                };

                var t3 = new Ticket
                {
                    Title = "Prośba o instalację klienta bazy danych DBeaver",
                    Description = "Potrzebuję klienta DBeaver na stanowisku analitycznym do odczytu raportów testowych.",
                    CategoryId = software.Id,
                    Priority = TicketPriority.Low,
                    Status = TicketStatus.Resolved,
                    CreatedById = requester1.Id,
                    AssignedToId = agent.Id,
                    CreatedAt = now.AddDays(-1),
                    UpdatedAt = now.AddHours(-18),
                    ResolvedAt = now.AddHours(-18),
                    Resolution = "Zainstalowano DBeaver Community i potwierdzono poprawne uruchomienie ze zgłaszającym."
                };

                db.Tickets.AddRange(t1, t2, t3);
                await db.SaveChangesAsync(cancellationToken);

                db.Comments.AddRange(
                    new Comment
                    {
                        TicketId = t2.Id,
                        AuthorId = agent.Id,
                        Body = "Przejąłem zgłoszenie. Proszę o podanie kodu błędu z klienta VPN.",
                        CreatedAt = now.AddHours(-5)
                    },
                    new Comment
                    {
                        TicketId = t2.Id,
                        AuthorId = requester1.Id,
                        Body = "Kod błędu to 0x800B0109, godzina w systemie jest poprawna.",
                        CreatedAt = now.AddHours(-4)
                    });

                await db.SaveChangesAsync(cancellationToken);
            }
        }
    }

    private static async Task<ApplicationUser?> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string displayName,
        string password,
        IEnumerable<string> roles,
        ILogger logger)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                DisplayName = displayName,
                IsActive = true
            };

            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                logger.LogWarning("Nie udało się utworzyć konta startowego {Email}.", email);
                return null;
            }
        }

        foreach (var role in roles)
        {
            if (!await userManager.IsInRoleAsync(user, role))
            {
                await userManager.AddToRoleAsync(user, role);
            }
        }

        return user;
    }
}
