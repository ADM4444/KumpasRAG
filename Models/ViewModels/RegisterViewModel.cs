// Models/ViewModels/RegisterViewModel.cs
using System.ComponentModel.DataAnnotations;
namespace Kumpas.Models.ViewModels;

public class RegisterViewModel
{
    [Required, MinLength(3), MaxLength(30)]
    [RegularExpression(@"^[a-zA-Z0-9_]+$",
        ErrorMessage = "Username may only contain letters, numbers, and underscores.")]
    public string Username { get; set; } = "";

    [Required, MaxLength(50)]
    public string DisplayName { get; set; } = "";

    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required, MinLength(8)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required, Compare(nameof(Password))]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";

    // "choose" or "hat" — set on the sorting step
    public string SortingMethod { get; set; } = "choose";
}