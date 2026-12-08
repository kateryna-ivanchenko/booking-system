using booking_system.data;
using booking_system.dto;
using booking_system.extensions;
using booking_system.models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace booking_system.controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _context;

    public UsersController(AppDbContext context)
    {
        _context = context;
    }

    // Register a new user or owner account
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponseDto>> Register([FromBody] RegisterUserDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) ||
            string.IsNullOrWhiteSpace(dto.Surname) ||
            string.IsNullOrWhiteSpace(dto.Email) ||
            string.IsNullOrWhiteSpace(dto.Password))
        {
            return BadRequest(new { message = "Name, surname, email, and password are required." });
        }

        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        var emailExists = await _context.Users.AnyAsync(u => u.Email.ToLower() == normalizedEmail);
        if (emailExists)
        {
            return Conflict(new { message = "An account with this email already exists." });
        }

        var hasher = new PasswordHasher<User>();
        var user = new User
        {
            Name = dto.Name.Trim(),
            Surname = dto.Surname.Trim(),
            Email = normalizedEmail,
            Role = dto.RegisterAsOwner ? "Owner" : "Guest",
            IsConfirmedOwner = false // Requires admin confirmation if Owner
        };
        user.PasswordHash = hasher.HashPassword(user, dto.Password);

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var response = new UserResponseDto
        {
            Id = user.Id,
            Name = user.Name,
            Surname = user.Surname,
            Email = user.Email,
            Role = user.Role,
            IsConfirmedOwner = user.IsConfirmedOwner
        };

        return CreatedAtAction(nameof(GetUserProfile), new { id = user.Id }, response);
    }

    // View user / property owner profile information (self or Admin)
    [HttpGet("{id}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponseDto>> GetUserProfile(int id)
    {
        if (id <= 0)
            return BadRequest(new { message = "User ID must be a positive integer." });

        var callerId = User.GetUserId();
        if (!callerId.HasValue)
            return Unauthorized(new { message = "Invalid token claims." });

        if (!User.IsAdmin() && callerId.Value != id)
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "You can only view your own profile unless you are an admin." });

        var user = await _context.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound(new { message = $"User with ID {id} was not found." });
        }

        return Ok(new UserResponseDto
        {
            Id = user.Id,
            Name = user.Name,
            Surname = user.Surname,
            Email = user.Email,
            Role = user.Role,
            IsConfirmedOwner = user.IsConfirmedOwner
        });
    }

    // Admin: Confirm property owner registration
    [HttpPatch("{id}/confirm-owner")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ConfirmOwner(int id)
    {
        if (id <= 0)
            return BadRequest(new { message = "User ID must be a positive integer." });

        var callerId = User.GetUserId();
        if (!callerId.HasValue)
            return Unauthorized(new { message = "Invalid token claims." });

        if (!User.IsAdmin())
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "Only admins can confirm property owners." });

        var user = await _context.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound(new { message = $"User with ID {id} was not found." });
        }

        if (user.Role != "Owner")
        {
            return BadRequest(new { message = "This user did not register as a property owner." });
        }

        user.IsConfirmedOwner = true;
        await _context.SaveChangesAsync();

        return Ok(new { message = $"Owner '{user.Name} {user.Surname}' has been confirmed." });
    }

    // Admin: Remove user or property owner from the system
    // User (own account) or Admin (any account): Remove user from the system
    [HttpDelete("{id}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteUser(int id)
    {
        if (id <= 0)
            return BadRequest(new { message = "User ID must be a positive integer." });

        var callerId = User.GetUserId();
        if (!callerId.HasValue)
            return Unauthorized(new { message = "Invalid token claims." });

        if (!User.IsAdmin() && callerId.Value != id)
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "You can only delete your own account unless you are an admin." });

        var user = await _context.Users.FindAsync(id);
        if (user == null)
            return NotFound(new { message = $"User with ID {id} was not found." });

        // 1. Owned properties -> their bookings & reviews
        var ownedPropertyIds = await _context.Properties
            .Where(p => p.OwnerId == id)
            .Select(p => p.Id)
            .ToListAsync();

        var guestBookingIds = await _context.Bookings
            .Where(b => b.GuestId == id)
            .Select(b => b.Id)
            .ToListAsync();

        var ownedPropertyBookingIds = await _context.Bookings
            .Where(b => ownedPropertyIds.Contains(b.PropertyId))
            .Select(b => b.Id)
            .ToListAsync();

        var allAffectedBookingIds = guestBookingIds
            .Union(ownedPropertyBookingIds)
            .ToList();

        var reviewsToDelete = await _context.Reviews
            .Where(r => r.ReviewerId == id ||
                        allAffectedBookingIds.Contains(r.BookingId) ||
                        ownedPropertyIds.Contains(r.PropertyId))
            .ToListAsync();

        var bookingsToDelete = await _context.Bookings
            .Where(b => allAffectedBookingIds.Contains(b.Id))
            .ToListAsync();

        var propertiesToDelete = await _context.Properties
            .Where(p => ownedPropertyIds.Contains(p.Id))
            .ToListAsync();

        _context.Reviews.RemoveRange(reviewsToDelete);
        _context.Bookings.RemoveRange(bookingsToDelete);
        _context.Properties.RemoveRange(propertiesToDelete);
        _context.Users.Remove(user);

        await _context.SaveChangesAsync();

        return NoContent();
    }
}