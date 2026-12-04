namespace booking_system.models;

public class Property
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public decimal PricePerNight { get; set; }
    public int MaxGuests { get; set; }
    public bool IsApproved { get; set; } = false; // Requires admin approval before public listing
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Foreign Keys & Navigation Properties
    public int CityId { get; set; }
    public City City { get; set; } = null!;

    public int OwnerId { get; set; }
    public User Owner { get; set; } = null!;
}