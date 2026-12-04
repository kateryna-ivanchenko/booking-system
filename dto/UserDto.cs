using System.ComponentModel.DataAnnotations;

namespace booking_system.dto;

public class RegisterUserDto
{
    [Required(AllowEmptyStrings = false, ErrorMessage = "Name is required.")]
    public required string Name { get; set; }

    [Required(AllowEmptyStrings = false, ErrorMessage = "Surname is required.")]
    public required string Surname { get; set; }

    [Required(AllowEmptyStrings = false, ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Email must be a valid email address.")]
    public required string Email { get; set; }

    [Required(AllowEmptyStrings = false, ErrorMessage = "Password is required.")]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters long.")]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,}$",
        ErrorMessage = "Password must be at least 8 characters and include an uppercase letter, a lowercase letter, and a number.")]
    public required string Password { get; set; }

    public bool RegisterAsOwner { get; set; } = false;
}

public class UserResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Surname { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsConfirmedOwner { get; set; }
}