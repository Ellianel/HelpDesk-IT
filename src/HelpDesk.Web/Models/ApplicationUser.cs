using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace HelpDesk.Web.Models;

public class ApplicationUser : IdentityUser
{
    [Required(ErrorMessage = "Nazwa wyświetlana jest wymagana.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Nazwa wyświetlana musi mieć od 2 do 80 znaków.")]
    [Display(Name = "Nazwa wyświetlana")]
    public string DisplayName { get; set; } = string.Empty;

    [Display(Name = "Aktywne")]
    public bool IsActive { get; set; } = true;

    public ICollection<Ticket> CreatedTickets { get; set; } = new List<Ticket>();
    public ICollection<Ticket> AssignedTickets { get; set; } = new List<Ticket>();
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
}
