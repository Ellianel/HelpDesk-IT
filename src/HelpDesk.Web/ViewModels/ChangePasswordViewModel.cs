using System.ComponentModel.DataAnnotations;

namespace HelpDesk.Web.ViewModels;

public class ChangePasswordViewModel
{
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public IReadOnlyList<string> Roles { get; set; } = [];

    [Required(ErrorMessage = "Podaj obecne hasło.")]
    [DataType(DataType.Password)]
    [Display(Name = "Obecne hasło")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Podaj nowe hasło.")]
    [DataType(DataType.Password)]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "Nowe hasło musi mieć co najmniej 8 znaków.")]
    [Display(Name = "Nowe hasło")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Potwierdź nowe hasło.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Nowe hasło i jego potwierdzenie muszą być identyczne.")]
    [Display(Name = "Powtórz nowe hasło")]
    public string ConfirmNewPassword { get; set; } = string.Empty;
}
