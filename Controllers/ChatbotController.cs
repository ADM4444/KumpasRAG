// Controllers/ChatbotController.cs
namespace Kumpas.Controllers;

using Kumpas.Services;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

public class ChatbotController : Controller
{
    private readonly RagService _rag;
    private readonly SupabaseService _db;
    private readonly AuthService _auth;

    public ChatbotController(RagService rag, SupabaseService db, AuthService auth)
    {
        _rag = rag;
        _db = db;
        _auth = auth;
    }

    /// <summary>
    /// POST /Chatbot/Ask
    /// Accepts { question: string, history: [{role, content}] }
    /// Returns { answer: string }
    /// Works for both logged-in users and guests.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Ask([FromBody] AskRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Question) || req.Question.Length > 1000)
            return BadRequest(new { error = "Question must be 1–1000 characters." });

        // ── Persist to Supabase (best-effort, non-blocking) ──
        var user = await _auth.GetCurrentUserAsync();
        var guestToken = _auth.GetOrCreateGuestToken();
        var sessionId = await _db.GetOrCreateSessionAsync(
            user?.Id.ToString(), guestToken);

        _ = _db.SaveChatbotMessageAsync(sessionId, "user", req.Question);

        // ── Call RAG ──────────────────────────────────────────
        var history = req.History
            .TakeLast(10)
            .Select(h => (h.Role, h.Content))
            .ToList();

        var answer = await _rag.AskAsync(req.Question, history);

        _ = _db.SaveChatbotMessageAsync(sessionId, "assistant", answer);

        return Ok(new { answer });
    }

    public record HistoryItem(string Role, string Content);
    public record AskRequest(string Question, List<HistoryItem> History);
}