// Models/ViewModels/ChatViewModel.cs
using System.ComponentModel.DataAnnotations;
namespace Kumpas.Models.ViewModels;

public class ChatViewModel
{
    public AppUser CurrentUser { get; set; } = null!;
    public House House { get; set; }
    public HouseDetails HouseInfo { get; set; } = null!;
    public List<HouseMessage> RecentMessages { get; set; } = new();
    public List<AppUser> OnlineMembers { get; set; } = new();  // simplified
}