// Models/ViewModels/SortingHatViewModel.cs
using System.ComponentModel.DataAnnotations;
namespace Kumpas.Models.ViewModels;

public class SortingHatViewModel
{
    public string UserId { get; set; } = "";
    // populated by POST — which house the hat chose OR what the user picked
    public House? AssignedHouse { get; set; }
    // If true, show the random "ceremony" animation
    public bool IsRandom { get; set; }
}