using System.ComponentModel.DataAnnotations;

namespace booking_system.dto;

public class CreateCityDto
{
    [Required(AllowEmptyStrings = false, ErrorMessage = "Name is required.")]
    public required string Name { get; set; }

    [Required(AllowEmptyStrings = false, ErrorMessage = "Country is required.")]
    public required string Country { get; set; }
}
