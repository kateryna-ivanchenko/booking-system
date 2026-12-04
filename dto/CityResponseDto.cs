namespace booking_system.dto;

public class CityResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = String.Empty;
    public string Country { get; set; } = String.Empty;
    public int PropertyCount { get; set; }
}