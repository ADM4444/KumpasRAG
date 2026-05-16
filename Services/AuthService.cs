// Services/AuthService.cs
using Kumpas.Models;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Text;

namespace Kumpas.Services;

public class AuthService
{
    private readonly IHttpContextAccessor _http;
    private readonly SupabaseService      _db;
    private readonly string               _jwtSecret;
    private const string TokenCookie = "kumpas_token";
    private const string UserIdKey   = "current_user_id";

    public AuthService(
        IHttpContextAccessor http,
        SupabaseService db,
        IConfiguration config)
    {
        _http      = http;
        _db        = db;
        _jwtSecret = config["Supabase:JwtSecret"]!;
    }

    /// <summary>
    /// Store the Supabase JWT in an HttpOnly cookie and userId in session.
    /// </summary>
    public void SetSession(string accessToken, string userId)
    {
        var ctx = _http.HttpContext!;
        ctx.Response.Cookies.Append(TokenCookie, accessToken, new CookieOptions
        {
            HttpOnly = true,
            Secure   = true,
            SameSite = SameSiteMode.Lax,
            Expires  = DateTimeOffset.UtcNow.AddDays(7)
        });
        ctx.Session.SetString(UserIdKey, userId);
    }

    /// <summary>Returns the current user's profile, or null if not authenticated.</summary>
    public async Task<AppUser?> GetCurrentUserAsync()
    {
        var ctx    = _http.HttpContext!;
        var userId = ctx.Session.GetString(UserIdKey);

        if (string.IsNullOrEmpty(userId))
        {
            // Try to recover userId from JWT cookie
            var token = ctx.Request.Cookies[TokenCookie];
            if (string.IsNullOrEmpty(token)) return null;
            userId = ExtractUserIdFromJwt(token);
            if (userId == null) return null;
        }

        var user = await _db.GetProfileAsync(userId);
        if (user != null)
        {
            user.AccessToken = ctx.Request.Cookies[TokenCookie];
        }
        return user;
    }

    public void ClearSession()
    {
        var ctx = _http.HttpContext!;
        ctx.Response.Cookies.Delete(TokenCookie);
        ctx.Session.Clear();
    }

    public bool IsAuthenticated()
    {
        var ctx   = _http.HttpContext!;
        var token = ctx.Request.Cookies[TokenCookie];
        if (string.IsNullOrEmpty(token)) return false;
        return ValidateJwt(token);
    }

    private bool ValidateJwt(string token)
    {
        try
        {
            var handler = new JwtSecurityTokenHandler();
            handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey         = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(_jwtSecret)),
                ValidateIssuer   = false,
                ValidateAudience = false,
                ClockSkew        = TimeSpan.Zero
            }, out _);
            return true;
        }
        catch { return false; }
    }

    private string? ExtractUserIdFromJwt(string token)
    {
        try
        {
            var handler = new JwtSecurityTokenHandler();
            var jwt     = handler.ReadJwtToken(token);
            return jwt.Subject
                ?? jwt.Claims.FirstOrDefault(c => c.Type == "sub")?.Value;
        }
        catch { return null; }
    }

    /// <summary>
    /// Get or create an anonymous session token for the chatbot (guests).
    /// Stored in session cookie.
    /// </summary>
    public string GetOrCreateGuestToken()
    {
        var ctx = _http.HttpContext!;
        var key = "guest_session_token";
        var token = ctx.Session.GetString(key);
        if (string.IsNullOrEmpty(token))
        {
            token = Guid.NewGuid().ToString("N");
            ctx.Session.SetString(key, token);
        }
        return token;
    }
}
