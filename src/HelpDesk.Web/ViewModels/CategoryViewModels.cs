using System.ComponentModel.DataAnnotations;

namespace HelpDesk.Web.ViewModels;

public class CategoryListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int TicketsCount { get; set; }
}

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Nazwa kategorii jest wymagana.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "Nazwa kategorii musi mieć od 2 do 60 znaków.")]
    [Display(Name = "Nazwa kategorii")]
    public string Name { get; set; } = string.Empty;
}

public class CategoriesIndexViewModel
{
    public IReadOnlyList<CategoryListItemViewModel> Categories { get; set; } = [];
    public CategoryFormViewModel NewCategory { get; set; } = new();
}
