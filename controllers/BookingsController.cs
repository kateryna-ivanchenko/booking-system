using booking_system.data;
using booking_system.dto;
using booking_system.extensions;
using booking_system.models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace booking_system.controllers;

[ApiController]
[Route("api/[controller]")]
public class BookingsController : ControllerBase
{
    private readonly AppDbContext _context;

    public BookingsController(AppDbContext context)
    {
        _context = context;
    }

    // View booking history (?guestId=...) or incoming requests for an owner (?ownerId=...)
    [HttpGet]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IEnumerable<BookingResponseDto>>> GetBookings(
        [FromQuery] int? guestId,
        [FromQuery] int? ownerId,
        [FromQuery] string? status)
    {
        var callerId = User.GetUserId();
        if (!callerId.HasValue)
            return Unauthorized(new { message = "Invalid token claims." });

        if (guestId.HasValue && guestId.Value <= 0)
            return BadRequest(new { message = "guestId must be a positive integer." });

        if (ownerId.HasValue && ownerId.Value <= 0)
            return BadRequest(new { message = "ownerId must be a positive integer." });

        var isAdmin = User.IsAdmin();
        var isOwner = User.IsInRole("Owner");

        if (!isAdmin)
        {
            if (guestId.HasValue && guestId.Value != callerId.Value)
                return StatusCode(StatusCodes.Status403Forbidden,
                    new { message = "You can only filter bookings by your own guestId." });

            if (ownerId.HasValue && (!isOwner || ownerId.Value != callerId.Value))
                return StatusCode(StatusCodes.Status403Forbidden,
                    new { message = "You can only filter bookings by your own ownerId." });
        }

        var query = _context.Bookings.AsNoTracking().AsQueryable();

        if (isAdmin)
        {
            if (guestId.HasValue)
                query = query.Where(b => b.GuestId == guestId.Value);

            if (ownerId.HasValue)
                query = query.Where(b => b.Property.OwnerId == ownerId.Value);
        }
        else if (isOwner)
        {
            query = query.Where(b => b.GuestId == callerId.Value || b.Property.OwnerId == callerId.Value);

            if (guestId.HasValue)
                query = query.Where(b => b.GuestId == guestId.Value);

            if (ownerId.HasValue)
                query = query.Where(b => b.Property.OwnerId == ownerId.Value);
        }
        else
        {
            // Standard Guest: only bookings made as a guest
            query = query.Where(b => b.GuestId == callerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(b => b.Status.ToLower() == status.Trim().ToLower());

        var bookings = await query
            .OrderByDescending(b => b.CreatedAt)
            .Select(b => new BookingResponseDto
            {
                Id = b.Id,
                CheckInDate = b.CheckInDate,
                CheckOutDate = b.CheckOutDate,
                GuestsCount = b.GuestsCount,
                TotalPrice = b.TotalPrice,
                Status = b.Status,
                PropertyId = b.PropertyId,
                PropertyTitle = b.Property.Title,
                GuestId = b.GuestId,
                GuestName = $"{b.Guest.Name} {b.Guest.Surname}",
                OwnerId = b.Property.OwnerId
            })
            .ToListAsync();

        return Ok(bookings);
    }

    // Guest: Create a new booking request
    [HttpPost]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BookingResponseDto>> CreateBooking([FromBody] CreateBookingDto dto)
    {
        var callerId = User.GetUserId();
        if (!callerId.HasValue)
            return Unauthorized(new { message = "Invalid token claims." });

        var checkIn = DateTime.SpecifyKind(dto.CheckInDate.Date, DateTimeKind.Utc);
        var checkOut = DateTime.SpecifyKind(dto.CheckOutDate.Date, DateTimeKind.Utc);

        if (checkIn < DateTime.Now || checkOut < DateTime.Now)
        {
            return BadRequest(new { message = "Check-in and check-out date must be after the current time." });
        }

        if (checkOut <= checkIn)
        {
            return BadRequest(new { message = "Check-out date must be after check-in date." });
        }

        if (dto.GuestsCount <= 0)
        {
            return BadRequest(new { message = "At least 1 guest is required." });
        }

        var guest = await _context.Users.FindAsync(callerId.Value);
        if (guest == null)
        {
            return BadRequest(new { message = $"Guest with ID {callerId.Value} was not found." });
        }

        var property = await _context.Properties.FindAsync(dto.PropertyId);
        if (property == null || !property.IsApproved)
        {
            return BadRequest(new { message = "Property does not exist or is not approved for booking." });
        }

        if (property.OwnerId == callerId.Value)
        {
            return BadRequest(new { message = "Property owners cannot book their own listings." });
        }

        if (dto.GuestsCount > property.MaxGuests)
        {
            return BadRequest(new { message = $"Property accommodates a maximum of {property.MaxGuests} guests." });
        }

        // Prevent overlapping dates with existing Pending or Confirmed bookings
        var hasOverlap = await _context.Bookings.AnyAsync(b =>
            b.PropertyId == dto.PropertyId &&
            (b.Status == "Pending" || b.Status == "Confirmed") &&
            checkIn < b.CheckOutDate &&
            checkOut > b.CheckInDate);

        if (hasOverlap)
        {
            return Conflict(new { message = "The property is already booked for the selected dates." });
        }

        int nights = (checkOut - checkIn).Days;
        decimal totalPrice = nights * property.PricePerNight;

        var booking = new Booking
        {
            PropertyId = dto.PropertyId,
            GuestId = callerId.Value,
            CheckInDate = checkIn,
            CheckOutDate = checkOut,
            GuestsCount = dto.GuestsCount,
            TotalPrice = totalPrice,
            Status = "Pending"
        };

        _context.Bookings.Add(booking);
        await _context.SaveChangesAsync();

        var response = new BookingResponseDto
        {
            Id = booking.Id,
            CheckInDate = booking.CheckInDate,
            CheckOutDate = booking.CheckOutDate,
            GuestsCount = booking.GuestsCount,
            TotalPrice = booking.TotalPrice,
            Status = booking.Status,
            PropertyId = property.Id,
            PropertyTitle = property.Title,
            GuestId = guest.Id,
            GuestName = $"{guest.Name} {guest.Surname}",
            OwnerId = property.OwnerId
        };

        return CreatedAtAction(nameof(GetBookings), new { id = booking.Id }, response);
    }

    // Guest: Edit an active booking (dates or guest count)
    [HttpPut("{id}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BookingResponseDto>> UpdateBooking(int id, [FromBody] UpdateBookingDto dto)
    {
        if (id <= 0)
            return BadRequest(new { message = "Booking ID must be a positive integer." });

        var callerId = User.GetUserId();
        if (!callerId.HasValue)
            return Unauthorized(new { message = "Invalid token claims." });

        var booking = await _context.Bookings
            .Include(b => b.Property)
            .Include(b => b.Guest)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (booking == null)
        {
            return NotFound(new { message = $"Booking with ID {id} was not found." });
        }

        if (booking.GuestId != callerId.Value)
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "You can only edit your own bookings." });
        }

        if (booking.Status == "Cancelled" || booking.Status == "Rejected" || booking.Status == "Completed")
        {
            return BadRequest(new { message = $"Cannot edit a booking with status '{booking.Status}'." });
        }

        var checkIn = DateTime.SpecifyKind(dto.CheckInDate.Date, DateTimeKind.Utc);
        var checkOut = DateTime.SpecifyKind(dto.CheckOutDate.Date, DateTimeKind.Utc);

        if (checkIn < DateTime.Now || checkOut < DateTime.Now)
        {
            return BadRequest(new { message = "Check-in and check-out date must be after the current time." });
        }

        if (checkOut <= checkIn)
        {
            return BadRequest(new { message = "Check-out date must be after check-in date." });
        }

        if (dto.GuestsCount <= 0 || dto.GuestsCount > booking.Property.MaxGuests)
        {
            return BadRequest(new { message = $"Guests count must be between 1 and {booking.Property.MaxGuests}." });
        }

        var hasOverlap = await _context.Bookings.AnyAsync(b =>
            b.Id != id &&
            b.PropertyId == booking.PropertyId &&
            (b.Status == "Pending" || b.Status == "Confirmed") &&
            checkIn < b.CheckOutDate &&
            checkOut > b.CheckInDate);

        if (hasOverlap)
        {
            return Conflict(new { message = "The updated dates overlap with another booking." });
        }

        int nights = (checkOut - checkIn).Days;
        booking.CheckInDate = checkIn;
        booking.CheckOutDate = checkOut;
        booking.GuestsCount = dto.GuestsCount;
        booking.TotalPrice = nights * booking.Property.PricePerNight;
        booking.Status = "Pending"; // Reset to Pending so owner re-confirms updated dates

        await _context.SaveChangesAsync();

        return Ok(new BookingResponseDto
        {
            Id = booking.Id,
            CheckInDate = booking.CheckInDate,
            CheckOutDate = booking.CheckOutDate,
            GuestsCount = booking.GuestsCount,
            TotalPrice = booking.TotalPrice,
            Status = booking.Status,
            PropertyId = booking.PropertyId,
            PropertyTitle = booking.Property.Title,
            GuestId = booking.GuestId,
            GuestName = $"{booking.Guest.Name} {booking.Guest.Surname}",
            OwnerId = booking.Property.OwnerId
        });
    }

    // Owner: Respond to booking request (Confirm, Reject, or mark Completed)
    [HttpPatch("{id}/status")]
    [Authorize(Roles = "Owner,Admin")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RespondToBooking(int id, [FromBody] UpdateBookingStatusDto dto)
    {
        if (id <= 0)
            return BadRequest(new { message = "Booking ID must be a positive integer." });

        var callerId = User.GetUserId();
        if (!callerId.HasValue)
            return Unauthorized(new { message = "Invalid token claims." });

        if (!User.IsAdmin() && !User.IsConfirmedOwner())
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "Only confirmed property owners or admins can update booking status." });

        var booking = await _context.Bookings
            .Include(b => b.Property)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (booking == null)
        {
            return NotFound(new { message = $"Booking with ID {id} was not found." });
        }

        if (!User.IsAdmin() && booking.Property.OwnerId != callerId.Value)
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "Only the property owner can respond to this booking request." });
        }

        var allowedStatuses = new[] { "Confirmed", "Rejected", "Completed" };
        var matchedStatus =
            allowedStatuses.FirstOrDefault(s => s.Equals(dto.Status.Trim(), StringComparison.OrdinalIgnoreCase));

        if (matchedStatus == null)
        {
            return BadRequest(new { message = "Status must be 'Confirmed', 'Rejected', or 'Completed'." });
        }

        if (booking.Status == "Cancelled")
        {
            return BadRequest(new { message = "Cannot update a booking that was cancelled by the guest." });
        }

        booking.Status = matchedStatus;
        await _context.SaveChangesAsync();

        return Ok(new { message = $"Booking #{booking.Id} status updated to '{booking.Status}'." });
    }

    // Guest: Cancel an upcoming booking
    [HttpPatch("{id}/cancel")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CancelBooking(int id)
    {
        if (id <= 0)
            return BadRequest(new { message = "Booking ID must be a positive integer." });

        var callerId = User.GetUserId();
        if (!callerId.HasValue)
            return Unauthorized(new { message = "Invalid token claims." });

        var booking = await _context.Bookings.FindAsync(id);
        if (booking == null)
        {
            return NotFound(new { message = $"Booking with ID {id} was not found." });
        }

        if (booking.GuestId != callerId.Value)
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "You can only cancel your own bookings." });
        }

        if (booking.Status == "Cancelled" || booking.Status == "Completed")
        {
            return BadRequest(
                new { message = $"Booking cannot be cancelled because it is already '{booking.Status}'." });
        }

        booking.Status = "Cancelled";
        await _context.SaveChangesAsync();

        return Ok(new { message = $"Booking #{booking.Id} has been cancelled." });
    }
}