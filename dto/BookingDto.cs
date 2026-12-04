using System.ComponentModel.DataAnnotations;

namespace booking_system.dto;

public class CreateBookingDto
{
    [Range(1, int.MaxValue, ErrorMessage = "PropertyId must be a valid positive ID.")]
    public required int PropertyId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "GuestId must be a valid positive ID.")]
    public required int GuestId { get; set; }

    public required DateTime CheckInDate { get; set; }

    public required DateTime CheckOutDate { get; set; }

    [Range(1, 100, ErrorMessage = "GuestsCount must be at least 1.")]
    public required int GuestsCount { get; set; }
}

public class UpdateBookingDto
{
    [Range(1, int.MaxValue, ErrorMessage = "GuestId must be a valid positive ID.")]
    public required int GuestId { get; set; }

    public required DateTime CheckInDate { get; set; }

    public required DateTime CheckOutDate { get; set; }

    [Range(1, 100, ErrorMessage = "GuestsCount must be at least 1.")]
    public required int GuestsCount { get; set; }
}

public class UpdateBookingStatusDto
{
    [Range(1, int.MaxValue, ErrorMessage = "OwnerId must be a valid positive ID.")]
    public required int OwnerId { get; set; }

    [Required(AllowEmptyStrings = false, ErrorMessage = "Status is required.")]
    public required string Status { get; set; }
}

public class BookingResponseDto
{
    public int Id { get; set; }
    public DateTime CheckInDate { get; set; }
    public DateTime CheckOutDate { get; set; }
    public int GuestsCount { get; set; }
    public decimal TotalPrice { get; set; }
    public string Status { get; set; } = string.Empty;
    public int PropertyId { get; set; }
    public string PropertyTitle { get; set; } = string.Empty;
    public int GuestId { get; set; }
    public string GuestName { get; set; } = string.Empty;
    public int OwnerId { get; set; }
}