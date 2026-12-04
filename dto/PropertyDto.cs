using System.ComponentModel.DataAnnotations;

namespace booking_system.dto;

public class CreatePropertyDto
{
    [Required(AllowEmptyStrings = false, ErrorMessage = "Title is required.")]
    public required string Title { get; set; }

    [Required(AllowEmptyStrings = false, ErrorMessage = "Description is required.")]
    public required string Description { get; set; }

    [Required(AllowEmptyStrings = false, ErrorMessage = "Address is required.")]
    public required string Address { get; set; }

    [Range(0.01, 100000, ErrorMessage = "PricePerNight must be greater than 0.")]
    public required decimal PricePerNight { get; set; }

    [Range(1, 100, ErrorMessage = "MaxGuests must be at least 1.")]
    public required int MaxGuests { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "CityId must be a valid positive ID.")]
    public required int CityId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "OwnerId must be a valid positive ID.")]
    public required int OwnerId { get; set; }
}

public class UpdatePropertyDto
{
    [Required(AllowEmptyStrings = false, ErrorMessage = "Title is required.")]
    public required string Title { get; set; }

    [Required(AllowEmptyStrings = false, ErrorMessage = "Description is required.")]
    public required string Description { get; set; }

    [Required(AllowEmptyStrings = false, ErrorMessage = "Address is required.")]
    public required string Address { get; set; }

    [Range(0.01, 100000, ErrorMessage = "PricePerNight must be greater than 0.")]
    public required decimal PricePerNight { get; set; }

    [Range(1, 100, ErrorMessage = "MaxGuests must be at least 1.")]
    public required int MaxGuests { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "CityId must be a valid positive ID.")]
    public required int CityId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "OwnerId must be a valid positive ID.")]
    public required int OwnerId { get; set; }
}

public class PropertyResponseDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public decimal PricePerNight { get; set; }
    public int MaxGuests { get; set; }
    public bool IsApproved { get; set; }
    public int CityId { get; set; }
    public string CityName { get; set; } = string.Empty;
    public int OwnerId { get; set; }
    public string OwnerName { get; set; } = string.Empty;
}