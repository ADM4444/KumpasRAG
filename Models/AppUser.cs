// Models/AppUser.cs
namespace Kumpas.Models;

public class AppUser
{
    public Guid   Id          { get; set; }
    public string Username    { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public House? House       { get; set; }
    public string? AvatarUrl  { get; set; }
    public string? Bio        { get; set; }
    public string? WandType   { get; set; }
    public string? Patronus   { get; set; }
    public DateTime CreatedAt { get; set; }

    // Not stored — set from JWT
    public string? AccessToken { get; set; }

    public bool IsSorted => House.HasValue;
    public HouseDetails? HouseDetails =>
        House.HasValue ? HouseInfo.Details[House.Value] : null;
}


