using System.ComponentModel.DataAnnotations;

namespace HelpDesk.Web.Models;

public class Category
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Nazwa kategorii jest wymagana.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "Nazwa kategorii musi mieć od 2 do 60 znaków.")]
    [Display(Name = "Nazwa kategorii")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(60)]
    public string NormalizedName { get; set; } = string.Empty;

    [Display(Name = "Aktywna")]
    public bool IsActive { get; set; } = true;

    public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();

    public static string Normalize(string name) =>
        name.Trim().ToUpperInvariant();
}
