namespace booking_system.models;

public class City
{
    public int Id { get; set; }
    public string Name { get; set; } = String.Empty;
    public string Country { get; set; } = String.Empty;
    // public ICollection<Property> Properties { get; set; } = new List<Property>();
}