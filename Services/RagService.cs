// Services/RagService.cs
using System.Text.Json;

namespace Kumpas.Services;

/// <summary>
/// Calls your existing RAG implementation via HTTP.
/// Adapt the request/response shape to match your RAG API.
/// </summary>
public class RagService
{
	private readonly IHttpClientFactory _factory;
	private readonly ILogger<RagService> _logger;

	public RagService(IHttpClientFactory factory, ILogger<RagService> logger)
	{
		_factory = factory;
		_logger = logger;
	}

	/// <summary>
	/// Send a question to the RAG API and return the answer.
	/// Adjust the request/response DTO to match YOUR RAG implementation.
	/// </summary>
	public async Task<string> AskAsync(string question, List<(string role, string content)> history)
	{
		try
		{
			var client = _factory.CreateClient("RagClient");

			// ── Adapt this payload to your RAG API's schema ──
			var payload = new
			{
				question = question,
				history = history.Select(h => new { role = h.role, content = h.content }).ToList(),
				// Add any other params your RAG expects, e.g.:
				// top_k = 5,
				// collection = "harry_potter"
			};

			var json = JsonSerializer.Serialize(payload);
			var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

			// ── Adjust the endpoint to your RAG API ──
			var response = await client.PostAsync("/ask", content);
			if (!response.IsSuccessStatusCode)
			{
				_logger.LogWarning("RAG API returned {Status}", response.StatusCode);
				return FallbackResponse();
			}

			var responseJson = await response.Content.ReadAsStringAsync();

			// ── Adjust this to match your RAG API's response shape ──
			// Example: { "answer": "...", "sources": [...] }
			using var doc = JsonDocument.Parse(responseJson);
			var root = doc.RootElement;

			if (root.TryGetProperty("answer", out var answerEl))
				return answerEl.GetString() ?? FallbackResponse();

			// Alternative: some RAGs return { "response": "..." }
			if (root.TryGetProperty("response", out var responseEl))
				return responseEl.GetString() ?? FallbackResponse();

			return FallbackResponse();
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "RAG service failed");
			return FallbackResponse();
		}
	}

	private static string FallbackResponse() =>
		"The magic seems to be interfering with my connection to the wizarding archives. " +
		"Perhaps try again, or rephrase your question for the sorting hat's library.";
}
