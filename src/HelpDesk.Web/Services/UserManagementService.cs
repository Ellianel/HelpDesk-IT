using HelpDesk.Web.Data;
using HelpDesk.Web.Models;
using HelpDesk.Web.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Web.Services;

public sealed record UserManagementResult(bool Succeeded, IReadOnlyList<string> Errors, string? SuccessMessage = null)
{
    public static UserManagementResult Ok(string message) => new(true, [], message);
    public static UserManagementResult Fail(params string[] errors) => new(false, errors);
}

public sealed class UserManagementService(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    ILogger<UserManagementService> logger)
{
    public async Task<UserManagementResult> CreateUserAsync(
        string email,
        string displayName,
        string initialPassword,
        bool isActive,
        IReadOnlyCollection<string> requestedRoles,
        string actorUserId,
        CancellationToken cancellationToken = default)
    {
        var trimmedEmail = email.Trim();
        var trimmedName = displayName.Trim();
        var validRoles = requestedRoles
            .Where(r => AppRoles.All.Contains(r))
            .Distinct()
            .ToList();

        if (validRoles.Count == 0)
        {
            return UserManagementResult.Fail("Wybierz co najmniej jedną rolę dla konta.");
        }

        var existing = await userManager.FindByEmailAsync(trimmedEmail);
        if (existing is not null)
        {
            return UserManagementResult.Fail("Konto o podanym adresie e-mail już istnieje.");
        }

        var user = new ApplicationUser
        {
            UserName = trimmedEmail,
            Email = trimmedEmail,
            EmailConfirmed = true,
            DisplayName = trimmedName,
            IsActive = isActive
        };

        var createResult = await userManager.CreateAsync(user, initialPassword);
        if (!createResult.Succeeded)
        {
            return UserManagementResult.Fail(TranslateIdentityErrors(createResult.Errors));
        }

        var roleResult = await userManager.AddToRolesAsync(user, validRoles);
        if (!roleResult.Succeeded)
        {
            return UserManagementResult.Fail(TranslateIdentityErrors(roleResult.Errors));
        }

        logger.LogInformation(
            "SecurityEvent={Event} ActorUserId={ActorUserId} TargetUserId={TargetUserId} IsActive={IsActive} Roles={Roles} Outcome={Outcome}",
            "UserCreated",
            actorUserId,
            user.Id,
            user.IsActive,
            string.Join(",", validRoles),
            "Success");

        return UserManagementResult.Ok($"Utworzono konto dla „{user.DisplayName}” ({user.Email}).");
    }

    public async Task<UserManagementResult> UpdateUserAsync(
        string targetUserId,
        string displayName,
        bool desiredActive,
        IReadOnlyCollection<string> requestedRoles,
        string actorUserId,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(targetUserId);
        if (user is null)
        {
            return UserManagementResult.Fail("Nie znaleziono konta użytkownika.");
        }

        var validRoles = requestedRoles
            .Where(r => AppRoles.All.Contains(r))
            .Distinct()
            .ToList();

        if (validRoles.Count == 0)
        {
            return UserManagementResult.Fail("Użytkownik musi posiadać co najmniej jedną rolę.");
        }

        var currentRoles = await userManager.GetRolesAsync(user);
        var currentlyAdmin = currentRoles.Contains(AppRoles.Admin);
        var willBeAdmin = validRoles.Contains(AppRoles.Admin);

        // WF-02 / PU-07: Ochrona ostatniego aktywnego administratora
        if (user.IsActive && currentlyAdmin && (!desiredActive || !willBeAdmin))
        {
            var adminsInRole = await userManager.GetUsersInRoleAsync(AppRoles.Admin);
            var otherActiveAdmins = adminsInRole.Count(a => a.IsActive && a.Id != user.Id);
            if (otherActiveAdmins == 0)
            {
                logger.LogWarning(
                    "SecurityEvent={Event} ActorUserId={ActorUserId} TargetUserId={TargetUserId} Outcome={Outcome}",
                    "UserUpdateBlocked",
                    actorUserId,
                    user.Id,
                    "LastActiveAdmin");

                return UserManagementResult.Fail(
                    "Nie można dezaktywować ani pozbawić roli ostatniego aktywnego administratora.");
            }
        }

        var currentlyAgent = currentRoles.Contains(AppRoles.Agent);
        var willBeAgent = validRoles.Contains(AppRoles.Agent);

        // Sekcja 3.1 / PU-07: Ochrona opiekuna z nierozwiązanymi zgłoszeniami
        if (currentlyAgent && (!desiredActive || !willBeAgent))
        {
            var hasOpenAssignedTickets = await db.Tickets
                .AsNoTracking()
                .AnyAsync(
                    t => t.AssignedToId == user.Id && t.Status != TicketStatus.Resolved,
                    cancellationToken);

            if (hasOpenAssignedTickets)
            {
                logger.LogWarning(
                    "SecurityEvent={Event} ActorUserId={ActorUserId} TargetUserId={TargetUserId} Outcome={Outcome}",
                    "UserUpdateBlocked",
                    actorUserId,
                    user.Id,
                    "HasOpenAssignedTickets");

                return UserManagementResult.Fail(
                    "Nie można dezaktywować pracownika ani odebrać mu roli „Pracownik helpdesku”, dopóki ma nierozwiązane przypisane zgłoszenia.");
            }
        }

        user.DisplayName = displayName.Trim();
        var activeChanged = user.IsActive != desiredActive;
        user.IsActive = desiredActive;

        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return UserManagementResult.Fail(TranslateIdentityErrors(updateResult.Errors));
        }

        var rolesToAdd = validRoles.Except(currentRoles).ToList();
        var rolesToRemove = currentRoles.Except(validRoles).ToList();

        if (rolesToAdd.Count > 0)
        {
            var addRes = await userManager.AddToRolesAsync(user, rolesToAdd);
            if (!addRes.Succeeded)
            {
                return UserManagementResult.Fail(TranslateIdentityErrors(addRes.Errors));
            }
        }

        if (rolesToRemove.Count > 0)
        {
            var remRes = await userManager.RemoveFromRolesAsync(user, rolesToRemove);
            if (!remRes.Succeeded)
            {
                return UserManagementResult.Fail(TranslateIdentityErrors(remRes.Errors));
            }
        }

        if (activeChanged || rolesToAdd.Count > 0 || rolesToRemove.Count > 0)
        {
            await userManager.UpdateSecurityStampAsync(user);
        }

        logger.LogInformation(
            "SecurityEvent={Event} ActorUserId={ActorUserId} TargetUserId={TargetUserId} IsActive={IsActive} Roles={Roles} Outcome={Outcome}",
            "UserUpdated",
            actorUserId,
            user.Id,
            user.IsActive,
            string.Join(",", validRoles),
            "Success");

        return UserManagementResult.Ok($"Zapisano zmiany dla konta „{user.DisplayName}”.");
    }

    public static string[] TranslateIdentityErrors(IEnumerable<IdentityError> errors)
    {
        return errors.Select(e => e.Code switch
        {
            "PasswordTooShort" => "Hasło musi mieć co najmniej 8 znaków.",
            "PasswordRequiresDigit" => "Hasło musi zawierać co najmniej jedną cyfrę.",
            "PasswordRequiresLower" => "Hasło musi zawierać co najmniej jedną małą literę.",
            "PasswordRequiresUpper" => "Hasło musi zawierać co najmniej jedną wielką literę.",
            "PasswordRequiresNonAlphanumeric" => "Hasło musi zawierać co najmniej jeden znak specjalny.",
            "PasswordMismatch" => "Obecne hasło jest nieprawidłowe.",
            "DuplicateEmail" or "DuplicateUserName" => "Konto o podanym adresie e-mail już istnieje.",
            _ => e.Description
        }).Distinct().ToArray();
    }
}
