using System.ComponentModel.DataAnnotations;

namespace booking_system.dto;

public class LoginDto
{
    [Required(AllowEmptyStrings = false, ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Email must be a valid email address.")]
    public required string Email { get; set; }

    [Required(AllowEmptyStrings = false, ErrorMessage = "Password is required.")]
    public required string Password { get; set; }
}

public class RefreshTokenDto
{
    [Required(AllowEmptyStrings = false, ErrorMessage = "Refresh token is required.")]
    public required string RefreshToken { get; set; }
}

public class AuthResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public int ExpiresInSeconds { get; set; }
    public int UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}