// Controllers/ChatController.cs
using Kumpas.Models;
using Kumpas.Models.ViewModels;
using Kumpas.Services;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using System.IO;

namespace Kumpas.Controllers;

public class ChatController : Controller
{
    private readonly AuthService _auth;
    private readonly SupabaseService _db;

    public ChatController(AuthService auth, SupabaseService db)
    {
        _auth = auth;
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> House()
    {
        var user = await _auth.GetCurrentUserAsync();
        if (user == null) return RedirectToAction("Login", "Account",
            new { returnUrl = "/Chat/House" });

        if (!user.IsSorted) return RedirectToAction("SortingHat", "Account",
            new { userId = user.Id });

        var house = user.House!.Value;
        var messages = await _db.GetRecentMessagesAsync(house, 60);
        var members = await _db.GetHouseMembersAsync(house);

        return View(new ChatViewModel
        {
            CurrentUser = user,
            House = house,
            HouseInfo = HouseInfo.Details[house],
            RecentMessages = messages,
            OnlineMembers = members,
        });
    }

    [HttpPost]
    public async Task<IActionResult> PostMessage()
    {
        // Read raw body (defensive: handles cases where model binding fails)
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync();
        if (string.IsNullOrWhiteSpace(body))
            return BadRequest(new { error = "Request body is required and must be valid JSON." });

        RawPostMessageRequest? raw;
        try
        {
            raw = JsonSerializer.Deserialize<RawPostMessageRequest>(body, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch
        {
            return BadRequest(new { error = "Invalid JSON body." });
        }

        if (raw == null)
            return BadRequest(new { error = "Request body is required and must be valid JSON." });

        var content = raw.Content?.Trim();
        if (string.IsNullOrWhiteSpace(content) || content.Length > 2000)
            return BadRequest(new { error = "Message must be between 1 and 2000 characters." });

        if (!Enum.TryParse<House>(raw.House ?? string.Empty, ignoreCase: true, out var house))
            return BadRequest(new { error = "Invalid house value." });

        var user = await _auth.GetCurrentUserAsync();
        if (user == null)
            return Unauthorized(new { error = "Not authenticated" });

        if (!user.IsSorted)
            return BadRequest(new { error = "You haven't been sorted yet." });

        // Ensure user posts to their own house only
        if (house != user.House!.Value)
            return Forbid();

        var msg = await _db.PostMessageAsync(user.Id.ToString(), user.House.Value, content);
        if (msg == null)
            return StatusCode(500, new { error = "Failed to post message." });

        return Ok(new
        {
            id = msg.Id,
            content = msg.Content,
            displayName = user.DisplayName,
            username = user.Username,
            avatarUrl = user.AvatarUrl,
            createdAt = msg.CreatedAt,
        });
    }

    // Accept flexible JSON: "content" and "house" (case-insensitive)
    private record RawPostMessageRequest(string? Content, string? House);

    public record PostMessageRequest(string Content, House House);
}