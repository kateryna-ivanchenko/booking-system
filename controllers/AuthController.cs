using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using booking_system.data;
using booking_system.dto;
using booking_system.extensions;
using booking_system.models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace booking_system.controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly PasswordHasher<User> _passwordHasher = new();

    public AuthController(
        AppDbContext context,
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory)
    {
        _context = context;
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;
    }

    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponseDto>> Login([FromBody] LoginDto dto)
    {
        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);

        if (user == null)
            return Unauthorized(new { message = "Invalid email or password." });

        var verifyResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password);
        if (verifyResult == PasswordVerificationResult.Failed)
            return Unauthorized(new { message = "Invalid email or password." });

        var response = await IssueTokensAsync(user);
        return Ok(response);
    }

    [HttpPost("refresh")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponseDto>> Refresh([FromBody] RefreshTokenDto dto)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.RefreshToken == dto.RefreshToken.Trim());

        if (user == null ||
            user.IsRefreshTokenRevoked ||
            !user.RefreshTokenExpiresAt.HasValue ||
            user.RefreshTokenExpiresAt.Value <= DateTime.UtcNow)
        {
            return Unauthorized(new { message = "Invalid or expired refresh token." });
        }

        var response = await IssueTokensAsync(user);
        return Ok(response);
    }

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout()
    {
        var callerId = User.GetUserId();
        if (!callerId.HasValue)
            return Unauthorized(new { message = "Invalid token claims." });

        var user = await _context.Users.FindAsync(callerId.Value);
        if (user == null)
            return Unauthorized(new { message = "User not found." });

        user.RefreshToken = null;
        user.RefreshTokenExpiresAt = null;
        user.IsRefreshTokenRevoked = true;

        await _context.SaveChangesAsync();

        return Ok(new { message = "Logged out and refresh token revoked." });
    }

    [HttpGet("github/login")]
    public IActionResult GitHubLogin()
    {
        var github = _configuration.GetSection("GitHubOAuth");
        var clientId = github["ClientId"];
        var callbackUrl = github["CallbackUrl"];

        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(callbackUrl))
            return BadRequest(new { message = "GitHub OAuth2 is not configured." });

        var state = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        Response.Cookies.Append("github_oauth_state", state, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            MaxAge = TimeSpan.FromMinutes(10)
        });

        var queryParams = new Dictionary<string, string?>
        {
            ["client_id"] = clientId,
            ["redirect_uri"] = callbackUrl,
            ["scope"] = "read:user user:email",
            ["state"] = state
        };

        var authorizeUrl = QueryHelpers.AddQueryString("https://github.com/login/oauth/authorize", queryParams);
        return Redirect(authorizeUrl);
    }

    [HttpGet("github/callback")]
    public async Task<ActionResult<AuthResponseDto>> GitHubCallback(
        [FromQuery] string? code,
        [FromQuery] string? state,
        [FromQuery] string? error)
    {
        if (!string.IsNullOrWhiteSpace(error))
            return BadRequest(new { message = $"GitHub OAuth error: {error}" });

        var expectedState = Request.Cookies["github_oauth_state"];
        Response.Cookies.Delete("github_oauth_state");

        if (string.IsNullOrWhiteSpace(code) ||
            string.IsNullOrWhiteSpace(state) ||
            string.IsNullOrWhiteSpace(expectedState) ||
            !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(state),
                Encoding.UTF8.GetBytes(expectedState)))
        {
            return BadRequest(new { message = "Invalid or missing OAuth state parameter." });
        }

        var github = _configuration.GetSection("GitHubOAuth");
        var client = _httpClientFactory.CreateClient();

        // 1. Exchange code for GitHub access token
        using var tokenRequest = new HttpRequestMessage(HttpMethod.Post, "https://github.com/login/oauth/access_token")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = github["ClientId"]!,
                ["client_secret"] = github["ClientSecret"]!,
                ["code"] = code,
                ["redirect_uri"] = github["CallbackUrl"]!
            })
        };
        tokenRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        var tokenResponse = await client.SendAsync(tokenRequest);
        if (!tokenResponse.IsSuccessStatusCode)
            return Unauthorized(new { message = "Failed to exchange authorization code with GitHub." });

        var tokenJson = await tokenResponse.Content.ReadAsStringAsync();
        using var tokenDoc = JsonDocument.Parse(tokenJson);

        if (tokenDoc.RootElement.TryGetProperty("error", out var oauthErr))
            return Unauthorized(new { message = $"GitHub token error: {oauthErr.GetString()}" });

        if (!tokenDoc.RootElement.TryGetProperty("access_token", out var accessTokenProp))
            return Unauthorized(new { message = "GitHub token response did not include an access_token." });

        var githubAccessToken = accessTokenProp.GetString();
        if (string.IsNullOrWhiteSpace(githubAccessToken))
            return Unauthorized(new { message = "GitHub access token is empty." });

        // 2. Fetch GitHub user profile (GitHub requires a User-Agent header)
        using var userRequest = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/user");
        userRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", githubAccessToken);
        userRequest.Headers.UserAgent.ParseAdd("booking-system-api");
        userRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

        var userResponse = await client.SendAsync(userRequest);
        if (!userResponse.IsSuccessStatusCode)
            return Unauthorized(new { message = "Failed to fetch user profile from GitHub." });

        var userJson = await userResponse.Content.ReadAsStringAsync();
        using var userDoc = JsonDocument.Parse(userJson);
        var root = userDoc.RootElement;

        var email = root.TryGetProperty("email", out var emailProp) && emailProp.ValueKind == JsonValueKind.String
            ? emailProp.GetString()?.Trim().ToLowerInvariant()
            : null;

        // 3. If profile email is null/private, fetch primary verified email from /user/emails
        if (string.IsNullOrWhiteSpace(email))
        {
            email = await GetPrimaryVerifiedGitHubEmailAsync(client, githubAccessToken);
        }

        if (string.IsNullOrWhiteSpace(email))
            return BadRequest(new { message = "No verified email address was found on the GitHub account." });

        var fullName = root.TryGetProperty("name", out var nameProp) && nameProp.ValueKind == JsonValueKind.String
            ? nameProp.GetString()?.Trim()
            : null;
        var login = root.TryGetProperty("login", out var loginProp) && loginProp.ValueKind == JsonValueKind.String
            ? loginProp.GetString()?.Trim()
            : "GitHubUser";

        var (firstName, lastName) = SplitName(fullName, login ?? "GitHubUser");

        // 4. Link existing local user or create a new Guest account
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email);
        if (user == null)
        {
            user = new User
            {
                Name = firstName,
                Surname = lastName,
                Email = email,
                PasswordHash = _passwordHasher.HashPassword(
                    new User(),
                    Convert.ToBase64String(RandomNumberGenerator.GetBytes(24))),
                Role = "Guest",
                IsConfirmedOwner = false
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();
        }

        // 5. Issue your API's JWT + rotated refresh token
        var authResponse = await IssueTokensAsync(user);
        return Ok(authResponse);
    }

    private static async Task<string?> GetPrimaryVerifiedGitHubEmailAsync(HttpClient client, string githubAccessToken)
    {
        using var emailsRequest = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/user/emails");
        emailsRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", githubAccessToken);
        emailsRequest.Headers.UserAgent.ParseAdd("booking-system-api");
        emailsRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

        var emailsResponse = await client.SendAsync(emailsRequest);
        if (!emailsResponse.IsSuccessStatusCode)
            return null;

        var emailsJson = await emailsResponse.Content.ReadAsStringAsync();
        using var emailsDoc = JsonDocument.Parse(emailsJson);
        if (emailsDoc.RootElement.ValueKind != JsonValueKind.Array)
            return null;

        string? fallbackVerifiedEmail = null;

        foreach (var item in emailsDoc.RootElement.EnumerateArray())
        {
            var addr = item.TryGetProperty("email", out var eProp) ? eProp.GetString()?.Trim().ToLowerInvariant() : null;
            var verified = item.TryGetProperty("verified", out var vProp) && vProp.ValueKind == JsonValueKind.True;
            var primary = item.TryGetProperty("primary", out var pProp) && pProp.ValueKind == JsonValueKind.True;

            if (string.IsNullOrWhiteSpace(addr) || !verified)
                continue;

            if (primary)
                return addr;

            fallbackVerifiedEmail ??= addr;
        }

        return fallbackVerifiedEmail;
    }

    private static (string FirstName, string LastName) SplitName(string? fullName, string fallback)
    {
        var source = string.IsNullOrWhiteSpace(fullName) ? fallback : fullName.Trim();
        var parts = source.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length == 0)
            return ("GitHub", "User");
        if (parts.Length == 1)
            return (parts[0], "User");

        return (parts[0], string.Join(' ', parts.Skip(1)));
    }

    private async Task<AuthResponseDto> IssueTokensAsync(User user)
    {
        var jwtSection = _configuration.GetSection("Jwt");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSection["Key"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var accessMinutes = int.TryParse(jwtSection["AccessTokenMinutes"], out var m) ? m : 30;
        var refreshDays = int.TryParse(jwtSection["RefreshTokenDays"], out var d) ? d : 7;

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim("isConfirmedOwner", user.IsConfirmedOwner.ToString().ToLowerInvariant())
        };

        var expiresAt = DateTime.UtcNow.AddMinutes(accessMinutes);
        var token = new JwtSecurityToken(
            issuer: jwtSection["Issuer"],
            audience: jwtSection["Audience"],
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAt,
            signingCredentials: credentials
        );

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(refreshDays);
        user.IsRefreshTokenRevoked = false;

        await _context.SaveChangesAsync();

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresInSeconds = accessMinutes * 60,
            UserId = user.Id,
            Email = user.Email,
            Role = user.Role
        };
    }
}