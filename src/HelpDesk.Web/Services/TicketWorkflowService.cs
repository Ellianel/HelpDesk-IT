using HelpDesk.Web.Data;
using HelpDesk.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Web.Services;

public enum WorkflowOutcome
{
    Success,
    NotFound,
    Forbidden,
    InvalidState,
    ValidationError,
    ConcurrencyConflict
}

public sealed record TicketWorkflowResult(WorkflowOutcome Outcome, string Message)
{
    public bool IsSuccess => Outcome == WorkflowOutcome.Success;
}

public sealed class TicketWorkflowService(
    ApplicationDbContext db,
    ILogger<TicketWorkflowService> logger)
{
    public async Task<TicketWorkflowResult> ClaimTicketAsync(
        int ticketId,
        string agentUserId,
        byte[] expectedRowVersion,
        CancellationToken cancellationToken = default)
    {
        if (expectedRowVersion.Length == 0)
        {
            return new TicketWorkflowResult(
                WorkflowOutcome.ConcurrencyConflict,
                "Brak wersji rekordu. Odśwież stronę i spróbuj ponownie.");
        }

        var ticket = await db.Tickets
            .FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken);

        if (ticket is null)
        {
            return new TicketWorkflowResult(WorkflowOutcome.NotFound, "Nie znaleziono zgłoszenia.");
        }

        // WF-09 / WF-11: Przejęcie możliwe wyłącznie dla stanu Nowe bez opiekuna
        if (ticket.Status != TicketStatus.New || ticket.AssignedToId is not null)
        {
            return new TicketWorkflowResult(
                WorkflowOutcome.InvalidState,
                "Zgłoszenie zostało już przejęte lub zakończone.");
        }

        if (!ticket.RowVersion.SequenceEqual(expectedRowVersion))
        {
            return new TicketWorkflowResult(
                WorkflowOutcome.ConcurrencyConflict,
                "Zgłoszenie zostało w międzyczasie zmienione lub przejęte przez inną osobę. Odświeżono aktualny stan.");
        }

        db.Entry(ticket).Property(t => t.RowVersion).OriginalValue = expectedRowVersion;

        ticket.AssignedToId = agentUserId;
        ticket.Status = TicketStatus.InProgress;
        ticket.UpdatedAt = DateTimeOffset.UtcNow;

        if (!db.Database.IsSqlServer())
        {
            ticket.RowVersion = Guid.NewGuid().ToByteArray();
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            logger.LogWarning(
                "SecurityEvent={Event} TicketId={TicketId} UserId={UserId} Outcome={Outcome}",
                "TicketClaim",
                ticketId,
                agentUserId,
                "ConcurrencyConflict");

            return new TicketWorkflowResult(
                WorkflowOutcome.ConcurrencyConflict,
                "Zgłoszenie zostało w międzyczasie przejęte przez inną osobę. Odświeżono aktualny stan.");
        }

        logger.LogInformation(
            "SecurityEvent={Event} TicketId={TicketId} UserId={UserId} Outcome={Outcome}",
            "TicketClaim",
            ticketId,
            agentUserId,
            "Success");

        return new TicketWorkflowResult(
            WorkflowOutcome.Success,
            $"Przejęto zgłoszenie #{ticketId}. Status zmieniono na „W realizacji”.");
    }

    public async Task<TicketWorkflowResult> AddCommentAsync(
        int ticketId,
        string authorUserId,
        bool isAgent,
        string? rawBody,
        CancellationToken cancellationToken = default)
    {
        var body = (rawBody ?? string.Empty).Trim();
        if (body.Length < 1 || body.Length > 2000)
        {
            return new TicketWorkflowResult(
                WorkflowOutcome.ValidationError,
                "Komentarz musi mieć od 1 do 2000 znaków.");
        }

        var ticket = await db.Tickets
            .FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken);

        // WF-08 / WN-02: Zgłaszający ma dostęp wyłącznie do własnych zgłoszeń (cudze ID → 404)
        if (ticket is null || (!isAgent && ticket.CreatedById != authorUserId))
        {
            return new TicketWorkflowResult(WorkflowOutcome.NotFound, "Nie znaleziono zgłoszenia.");
        }

        if (ticket.Status == TicketStatus.Resolved)
        {
            return new TicketWorkflowResult(
                WorkflowOutcome.InvalidState,
                "Nie można dodać komentarza do rozwiązanego zgłoszenia.");
        }

        var now = DateTimeOffset.UtcNow;
        var currentVersion = ticket.RowVersion;
        db.Entry(ticket).Property(t => t.RowVersion).OriginalValue = currentVersion;

        ticket.UpdatedAt = now;
        if (!db.Database.IsSqlServer())
        {
            ticket.RowVersion = Guid.NewGuid().ToByteArray();
        }

        db.Comments.Add(new Comment
        {
            TicketId = ticket.Id,
            AuthorId = authorUserId,
            Body = body,
            CreatedAt = now
        });

        try
        {
            // Sekcja 4.6: Jeśli sprawa została równocześnie zamknięta, concurrency token odrzuci zapis
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new TicketWorkflowResult(
                WorkflowOutcome.ConcurrencyConflict,
                "Stan zgłoszenia zmienił się w trakcie zapisu komentarza. Odśwież stronę i sprawdź status sprawy.");
        }

        return new TicketWorkflowResult(WorkflowOutcome.Success, "Dodano komentarz.");
    }

    public async Task<TicketWorkflowResult> ResolveTicketAsync(
        int ticketId,
        string agentUserId,
        byte[] expectedRowVersion,
        string? rawResolution,
        CancellationToken cancellationToken = default)
    {
        var resolution = (rawResolution ?? string.Empty).Trim();
        if (resolution.Length < 10 || resolution.Length > 5000)
        {
            return new TicketWorkflowResult(
                WorkflowOutcome.ValidationError,
                "Opis rozwiązania musi mieć od 10 do 5000 znaków.");
        }

        var ticket = await db.Tickets
            .FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken);

        if (ticket is null)
        {
            return new TicketWorkflowResult(WorkflowOutcome.NotFound, "Nie znaleziono zgłoszenia.");
        }

        // Sekcja 3.1 / WF-11: Brak bezpośredniego przejścia Nowe → Rozwiązane
        if (ticket.Status != TicketStatus.InProgress)
        {
            return new TicketWorkflowResult(
                WorkflowOutcome.InvalidState,
                "Rozwiązać można wyłącznie zgłoszenie w stanie „W realizacji”.");
        }

        // WF-10: Rozwiązuje wyłącznie przypisany opiekun
        if (ticket.AssignedToId != agentUserId)
        {
            logger.LogWarning(
                "SecurityEvent={Event} TicketId={TicketId} UserId={UserId} Outcome={Outcome}",
                "TicketResolve",
                ticketId,
                agentUserId,
                "ForbiddenNotAssignee");

            return new TicketWorkflowResult(
                WorkflowOutcome.Forbidden,
                "Zgłoszenie może rozwiązać wyłącznie przypisany opiekun.");
        }

        if (expectedRowVersion.Length == 0 || !ticket.RowVersion.SequenceEqual(expectedRowVersion))
        {
            return new TicketWorkflowResult(
                WorkflowOutcome.ConcurrencyConflict,
                "Zgłoszenie zostało w międzyczasie zmienione. Odświeżono aktualny stan.");
        }

        db.Entry(ticket).Property(t => t.RowVersion).OriginalValue = expectedRowVersion;

        var now = DateTimeOffset.UtcNow;
        ticket.Status = TicketStatus.Resolved;
        ticket.Resolution = resolution;
        ticket.ResolvedAt = now;
        ticket.UpdatedAt = now;

        if (!db.Database.IsSqlServer())
        {
            ticket.RowVersion = Guid.NewGuid().ToByteArray();
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new TicketWorkflowResult(
                WorkflowOutcome.ConcurrencyConflict,
                "Zgłoszenie zostało w międzyczasie zmienione. Odświeżono aktualny stan.");
        }

        logger.LogInformation(
            "SecurityEvent={Event} TicketId={TicketId} UserId={UserId} Outcome={Outcome}",
            "TicketResolve",
            ticketId,
            agentUserId,
            "Success");

        return new TicketWorkflowResult(
            WorkflowOutcome.Success,
            $"Zgłoszenie #{ticketId} zostało oznaczone jako rozwiązane.");
    }
}
