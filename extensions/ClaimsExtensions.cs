using System.Security.Claims;

namespace booking_system.extensions;

public static class ClaimsPrincipalExtensions
{
    public static int? GetUserId(this ClaimsPrincipal user)
    {
        var rawId = user.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? user.FindFirstValue("sub");
        return int.TryParse(rawId, out var id) && id > 0 ? id : null;
    }

    public static string? GetRole(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.Role);

    public static bool IsAdmin(this ClaimsPrincipal user) =>
        string.Equals(user.GetRole(), "Admin", StringComparison.OrdinalIgnoreCase);

    public static bool IsConfirmedOwner(this ClaimsPrincipal user) =>
        string.Equals(user.FindFirstValue("isConfirmedOwner"), "true", StringComparison.OrdinalIgnoreCase);
}