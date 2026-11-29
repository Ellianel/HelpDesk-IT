using System.ComponentModel.DataAnnotations;

namespace HelpDesk.Web.Models;

public class Comment
{
    public int Id { get; set; }

    [Required]
    public int TicketId { get; set; }
    public Ticket Ticket { get; set; } = null!;

    [Required]
    public string AuthorId { get; set; } = string.Empty;
    public ApplicationUser Author { get; set; } = null!;

    [Required(ErrorMessage = "Treść komentarza jest wymagana.")]
    [StringLength(2000, MinimumLength = 1, ErrorMessage = "Komentarz musi mieć od 1 do 2000 znaków.")]
    [Display(Name = "Komentarz")]
    public string Body { get; set; } = string.Empty;

    [Display(Name = "Dodano")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
