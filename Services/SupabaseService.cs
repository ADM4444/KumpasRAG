// Services/SupabaseService.cs
using Kumpas.Models;
using Supabase;
using System.Text.Json;
using System.Net.Http.Headers;

namespace Kumpas.Services;

/// <summary>
/// Wraps all Supabase REST API calls using the Supabase .NET client.
/// Initialized as a singleton — holds the configured client.
/// </summary>
public class SupabaseService
{
    private readonly Supabase.Client _client;
    private readonly string _serviceKey;
    private readonly string _baseUrl;
    private readonly ILogger<SupabaseService> _logger;

    public SupabaseService(IConfiguration config, ILogger<SupabaseService> logger)
    {
        _logger = logger;
        _baseUrl = config["Supabase:Url"]!;
        _serviceKey = config["Supabase:ServiceKey"]!;
        var anonKey = config["Supabase:AnonKey"]!;

        var options = new SupabaseOptions
        {
            AutoRefreshToken = false,
            AutoConnectRealtime = false
        };
        _client = new Supabase.Client(_baseUrl, anonKey, options);
        _client.InitializeAsync().GetAwaiter().GetResult();
    }

    // ──────────────────────────────────────────────────────────
    // AUTH
    // ──────────────────────────────────────────────────────────

    public async Task<(string accessToken, string userId)?> SignUpAsync(
    string email, string password, string username, string displayName)
    {
        try
        {
            var options = new Supabase.Gotrue.SignUpOptions
            {
                Data = new Dictionary<string, object>
                    {
                        { "username", username },
                        { "display_name", displayName }
                    }
            };

            var response = await _client.Auth.SignUp(
                Supabase.Gotrue.Constants.SignUpType.Email,
                email,
                password,
                options
            );

            if (response?.User == null)
                return null;

            return (response.AccessToken!, response.User.Id!);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SignUp failed for {Email}", email);
            return null;
        }
    }

    public async Task<(string accessToken, string userId)?> SignInAsync(string email, string password)
    {
        try
        {
            var response = await _client.Auth.SignIn(email, password);
            if (response?.User == null) return null;
            return (response.AccessToken!, response.User.Id!);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SignIn failed for {Email}", email);
            return null;
        }
    }

    // ──────────────────────────────────────────────────────────
    // PROFILES
    // ──────────────────────────────────────────────────────────

    public async Task<AppUser?> GetProfileAsync(string userId)
    {
        try
        {
            // Use REST API directly for flexibility
            using var http = CreateServiceClient();
            var resp = await http.GetAsync($"{_baseUrl}/rest/v1/profiles?id=eq.{userId}&select=*");
            if (!resp.IsSuccessStatusCode) return null;

            var json = await resp.Content.ReadAsStringAsync();
            var rows = JsonSerializer.Deserialize<List<ProfileRow>>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            return rows?.FirstOrDefault()?.ToAppUser();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "GetProfile failed for {UserId}", userId);
            return null;
        }
    }

    public async Task<bool> SetHouseAsync(string userId, House house)
    {
        try
        {
            using var http = CreateServiceClient();
            var body = JsonSerializer.Serialize(new { house = house.ToString() });
            var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
            var resp = await http.PatchAsync(
                $"{_baseUrl}/rest/v1/profiles?id=eq.{userId}", content);
            return resp.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SetHouse failed for {UserId}", userId);
            return false;
        }
    }

    public async Task<List<AppUser>> GetHouseMembersAsync(House house)
    {
        try
        {
            using var http = CreateServiceClient();
            var resp = await http.GetAsync(
                $"{_baseUrl}/rest/v1/profiles?house=eq.{house}&select=id,username,display_name,avatar_url&limit=50");
            if (!resp.IsSuccessStatusCode) return new();

            var json = await resp.Content.ReadAsStringAsync();
            var rows = JsonSerializer.Deserialize<List<ProfileRow>>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            return rows?.Select(r => r.ToAppUser()).ToList() ?? new();
        }
        catch { return new(); }
    }

    // ──────────────────────────────────────────────────────────
    // HOUSE MESSAGES
    // ──────────────────────────────────────────────────────────

    public async Task<List<HouseMessage>> GetRecentMessagesAsync(House house, int limit = 50)
    {
        try
        {
            using var http = CreateServiceClient();
            // Join with profiles to get display names
            var resp = await http.GetAsync(
                $"{_baseUrl}/rest/v1/house_messages" +
                $"?house=eq.{house}" +
                $"&select=id,house,user_id,content,created_at,profiles(username,display_name,avatar_url)" +
                $"&order=created_at.desc" +
                $"&limit={limit}");

            if (!resp.IsSuccessStatusCode) return new();

            var json = await resp.Content.ReadAsStringAsync();
            var rows = JsonSerializer.Deserialize<List<MessageRow>>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            return rows?
                .Select(r => r.ToHouseMessage())
                .OrderBy(m => m.CreatedAt)
                .ToList()
                ?? new();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "GetRecentMessages failed for {House}", house);
            return new();
        }
    }

    public async Task<HouseMessage?> PostMessageAsync(
        string userId, House house, string content)
    {
        try
        {
            using var http = CreateServiceClient();
            var body = JsonSerializer.Serialize(new
            {
                user_id = userId,
                house = house.ToString(),
                content = content.Trim()
            });
            var reqContent = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
            http.DefaultRequestHeaders.Add("Prefer", "return=representation");

            var resp = await http.PostAsync($"{_baseUrl}/rest/v1/house_messages", reqContent);
            if (!resp.IsSuccessStatusCode) return null;

            var json = await resp.Content.ReadAsStringAsync();
            var rows = JsonSerializer.Deserialize<List<MessageRow>>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            return rows?.FirstOrDefault()?.ToHouseMessage();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "PostMessage failed");
            return null;
        }
    }

    // ──────────────────────────────────────────────────────────
    // CHATBOT SESSIONS
    // ──────────────────────────────────────────────────────────

    public async Task<Guid> GetOrCreateSessionAsync(string? userId, string sessionToken)
    {
        try
        {
            using var http = CreateServiceClient();

            // Try find existing
            var query = userId != null
                ? $"user_id=eq.{userId}"
                : $"session_token=eq.{sessionToken}";

            var resp = await http.GetAsync(
                $"{_baseUrl}/rest/v1/chatbot_sessions?{query}&order=created_at.desc&limit=1");

            if (resp.IsSuccessStatusCode)
            {
                var json = await resp.Content.ReadAsStringAsync();
                var rows = JsonSerializer.Deserialize<List<SessionRow>>(json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (rows?.Count > 0) return rows[0].Id;
            }

            // Create new
            var body = JsonSerializer.Serialize(new
            {
                user_id = userId,
                session_token = sessionToken
            });
            var createContent = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
            http.DefaultRequestHeaders.TryAddWithoutValidation("Prefer", "return=representation");

            var createResp = await http.PostAsync($"{_baseUrl}/rest/v1/chatbot_sessions", createContent);
            var createJson = await createResp.Content.ReadAsStringAsync();
            var created = JsonSerializer.Deserialize<List<SessionRow>>(createJson,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            return created?.FirstOrDefault()?.Id ?? Guid.NewGuid();
        }
        catch
        {
            return Guid.NewGuid();
        }
    }

    public async Task SaveChatbotMessageAsync(Guid sessionId, string role, string content)
    {
        try
        {
            using var http = CreateServiceClient();
            var body = JsonSerializer.Serialize(new
            {
                session_id = sessionId,
                role = role,
                content = content
            });
            var reqContent = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
            await http.PostAsync($"{_baseUrl}/rest/v1/chatbot_messages", reqContent);
        }
        catch { /* non-critical */ }
    }

    // ──────────────────────────────────────────────────────────
    // HELPERS
    // ──────────────────────────────────────────────────────────

    private HttpClient CreateServiceClient()
    {
        var http = new HttpClient();
        http.DefaultRequestHeaders.Add("apikey", _serviceKey);
        http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", _serviceKey);

        // Content-Type is a content header and must not be added to DefaultRequestHeaders.
        // Use Accept for indicating expected response media type instead.
        http.DefaultRequestHeaders.Accept.Clear();
        http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        return http;
    }

    // ──────────────────────────────────────────────────────────
    // INNER DTOs (matching Supabase JSON column names)
    // ──────────────────────────────────────────────────────────

    private record ProfileRow(
        string Id,
        string Username,
        string? Display_Name,
        string? House,
        string? Avatar_Url,
        string? Bio,
        string? Wand_Type,
        string? Patronus,
        DateTime Created_At)
    {
        public AppUser ToAppUser() => new()
        {
            Id = Guid.Parse(Id),
            Username = Username,
            DisplayName = Display_Name ?? Username,
            House = House != null ? Enum.Parse<House>(House) : null,
            AvatarUrl = Avatar_Url,
            Bio = Bio,
            WandType = Wand_Type,
            Patronus = Patronus,
            CreatedAt = Created_At,
        };
    }

    private record ProfileJoinRow(
        string Username,
        string? Display_Name,
        string? Avatar_Url);

    private record MessageRow(
        string Id,
        string House,
        string User_Id,
        string Content,
        DateTime Created_At,
        ProfileJoinRow? Profiles)
    {
        public HouseMessage ToHouseMessage() => new()
        {
            Id = Guid.Parse(Id),
            House = Enum.Parse<House>(House),
            UserId = Guid.Parse(User_Id),
            Content = Content,
            CreatedAt = Created_At,
            Username = Profiles?.Username ?? "Unknown",
            DisplayName = Profiles?.Display_Name ?? Profiles?.Username ?? "Unknown",
            AvatarUrl = Profiles?.Avatar_Url,
        };
    }

    private record SessionRow(Guid Id, string Session_Token, string? User_Id);
}
