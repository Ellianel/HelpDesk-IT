using System.ComponentModel.DataAnnotations;

namespace HelpDesk.Web.ViewModels;

public class UserListItemViewModel
{
    public string Id { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public IReadOnlyList<string> Roles { get; set; } = [];
    public int OpenAssignedTicketsCount { get; set; }
}

public class CreateUserViewModel
{
    [Required(ErrorMessage = "Adres e-mail jest wymagany.")]
    [EmailAddress(ErrorMessage = "Podaj poprawny adres e-mail.")]
    [StringLength(256)]
    [Display(Name = "Adres e-mail (login)")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Nazwa wyświetlana jest wymagana.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Nazwa wyświetlana musi mieć od 2 do 80 znaków.")]
    [Display(Name = "Nazwa wyświetlana")]
    public string DisplayName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hasło początkowe jest wymagane.")]
    [DataType(DataType.Password)]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "Hasło musi mieć co najmniej 8 znaków.")]
    [Display(Name = "Hasło początkowe")]
    public string InitialPassword { get; set; } = string.Empty;

    [Display(Name = "Konto aktywne")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Role użytkownika")]
    public List<string> SelectedRoles { get; set; } = [];
}

public class EditUserViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Nazwa wyświetlana jest wymagana.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Nazwa wyświetlana musi mieć od 2 do 80 znaków.")]
    [Display(Name = "Nazwa wyświetlana")]
    public string DisplayName { get; set; } = string.Empty;

    [Display(Name = "Konto aktywne")]
    public bool IsActive { get; set; }

    [Display(Name = "Role użytkownika")]
    public List<string> SelectedRoles { get; set; } = [];

    public int OpenAssignedTicketsCount { get; set; }
}
