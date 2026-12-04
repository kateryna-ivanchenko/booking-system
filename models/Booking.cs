namespace booking_system.models;

public class Booking
{
    public int Id { get; set; }
    public DateTime CheckInDate { get; set; }
    public DateTime CheckOutDate { get; set; }
    public int GuestsCount { get; set; }
    public decimal TotalPrice { get; set; }
    public string Status { get; set; } = "Pending"; // "Pending", "Confirmed", "Rejected", "Cancelled", "Completed"
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Foreign Keys & Navigation Properties
    public int PropertyId { get; set; }
    public Property Property { get; set; } = null!;

    public int GuestId { get; set; }
    public User Guest { get; set; } = null!;
}