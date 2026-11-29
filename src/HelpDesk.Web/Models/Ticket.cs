using System.ComponentModel.DataAnnotations;

namespace HelpDesk.Web.Models;

public class Ticket
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Tytuł zgłoszenia jest wymagany.")]
    [StringLength(150, MinimumLength = 5, ErrorMessage = "Tytuł musi mieć od 5 do 150 znaków.")]
    [Display(Name = "Tytuł")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Opis problemu jest wymagany.")]
    [StringLength(5000, MinimumLength = 10, ErrorMessage = "Opis musi mieć od 10 do 5000 znaków.")]
    [Display(Name = "Opis")]
    public string Description { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Kategoria")]
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    [Display(Name = "Priorytet")]
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;

    [Display(Name = "Status")]
    public TicketStatus Status { get; set; } = TicketStatus.New;

    [Required]
    public string CreatedById { get; set; } = string.Empty;
    public ApplicationUser CreatedBy { get; set; } = null!;

    public string? AssignedToId { get; set; }
    public ApplicationUser? AssignedTo { get; set; }

    [Display(Name = "Utworzono")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    [Display(Name = "Zaktualizowano")]
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    [Display(Name = "Rozwiązano")]
    public DateTimeOffset? ResolvedAt { get; set; }

    [StringLength(5000, MinimumLength = 10, ErrorMessage = "Opis rozwiązania musi mieć od 10 do 5000 znaków.")]
    [Display(Name = "Rozwiązanie")]
    public string? Resolution { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = Guid.NewGuid().ToByteArray();

    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
}
