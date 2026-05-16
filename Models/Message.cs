// Models/Message.cs
namespace Kumpas.Models;

public class HouseMessage
{
    public Guid Id { get; set; }
    public House House { get; set; }
    public Guid UserId { get; set; }
    public string Content { get; set; } = "";
    public DateTime CreatedAt { get; set; }

    // Joined from profiles
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string? AvatarUrl { get; set; }
}

public class ChatbotMessage
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public string Role { get; set; } = "user"; // "user" | "assistant"
    public string Content { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}