using System.ComponentModel.DataAnnotations;

namespace booking_system.dto;

public class CreateReviewDto
{
    [Range(1, int.MaxValue, ErrorMessage = "BookingId must be a valid positive ID.")]
    public required int BookingId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "ReviewerId must be a valid positive ID.")]
    public required int ReviewerId { get; set; }

    [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5.")]
    public required int Rating { get; set; }

    [Required(AllowEmptyStrings = false, ErrorMessage = "Comment is required.")]
    public required string Comment { get; set; }
}

public class ReviewResponseDto
{
    public int Id { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public int BookingId { get; set; }
    public int ReviewerId { get; set; }
    public string ReviewerName { get; set; } = string.Empty;
    public int PropertyId { get; set; }
    public string PropertyTitle { get; set; } = string.Empty;
}