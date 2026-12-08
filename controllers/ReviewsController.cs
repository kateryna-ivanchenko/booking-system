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
public class ReviewsController : ControllerBase
{
    private readonly AppDbContext _context;

    public ReviewsController(AppDbContext context)
    {
        _context = context;
    }

    // View reviews for a property (?propertyId=...)
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ReviewResponseDto>>> GetReviews(
        [FromQuery] int? propertyId)
    {
        var query = _context.Reviews.AsNoTracking().AsQueryable();

        if (propertyId.HasValue)
        {
            if (propertyId.Value <= 0)
                return BadRequest(new { message = "propertyId must be a positive integer." });

            query = query.Where(r => r.PropertyId == propertyId.Value);
        }

        var reviews = await query
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReviewResponseDto
            {
                Id = r.Id,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt,
                BookingId = r.BookingId,
                ReviewerId = r.ReviewerId,
                ReviewerName = $"{r.Reviewer.Name} {r.Reviewer.Surname}",
                PropertyId = r.PropertyId,
                PropertyTitle = r.Property.Title
            })
            .ToListAsync();

        return Ok(reviews);
    }

    // Leave a review for a completed stay (Guest -> Property)
    [HttpPost]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReviewResponseDto>> CreateReview([FromBody] CreateReviewDto dto)
    {
        var callerId = User.GetUserId();
        if (!callerId.HasValue)
            return Unauthorized(new { message = "Invalid token claims." });

        if (dto.Rating < 1 || dto.Rating > 5)
        {
            return BadRequest(new { message = "Rating must be between 1 and 5." });
        }

        var booking = await _context.Bookings
            .Include(b => b.Property)
            .FirstOrDefaultAsync(b => b.Id == dto.BookingId);

        if (booking == null)
        {
            return BadRequest(new { message = $"Booking with ID {dto.BookingId} was not found." });
        }

        if (booking.Status != "Completed")
        {
            return BadRequest(new { message = "Reviews can only be submitted for Completed stays." });
        }

        var reviewer = await _context.Users.FindAsync(callerId.Value);
        if (reviewer == null)
        {
            return BadRequest(new { message = $"User with ID {callerId.Value} was not found." });
        }

        if (callerId.Value != booking.GuestId)
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "Only the guest who completed this booking can review the property." });
        }

        var alreadyReviewed = await _context.Reviews.AnyAsync(r =>
            r.BookingId == dto.BookingId && r.ReviewerId == callerId.Value);

        if (alreadyReviewed)
        {
            return Conflict(new { message = "You have already submitted a review for this booking." });
        }

        var review = new Review
        {
            BookingId = dto.BookingId,
            ReviewerId = callerId.Value,
            PropertyId = booking.PropertyId,
            Rating = dto.Rating,
            Comment = dto.Comment.Trim()
        };

        _context.Reviews.Add(review);
        await _context.SaveChangesAsync();

        var response = new ReviewResponseDto
        {
            Id = review.Id,
            Rating = review.Rating,
            Comment = review.Comment,
            CreatedAt = review.CreatedAt,
            BookingId = review.BookingId,
            ReviewerId = reviewer.Id,
            ReviewerName = $"{reviewer.Name} {reviewer.Surname}",
            PropertyId = booking.PropertyId,
            PropertyTitle = booking.Property.Title
        };

        return CreatedAtAction(nameof(GetReview), new { id = review.Id }, response);
    }

    // Admin: Moderate / remove inappropriate review
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteReview(int id)
    {
        if (id <= 0)
            return BadRequest(new { message = "Review ID must be a positive integer." });

        var callerId = User.GetUserId();
        if (!callerId.HasValue)
            return Unauthorized(new { message = "Invalid token claims." });

        if (!User.IsAdmin())
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "Only admins can delete reviews." });

        var review = await _context.Reviews.FindAsync(id);
        if (review == null)
        {
            return NotFound(new { message = $"Review with ID {id} was not found." });
        }

        _context.Reviews.Remove(review);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReviewResponseDto>> GetReview(int id)
    {
        if (id <= 0)
            return BadRequest(new { message = "Review ID must be a positive integer." });

        var review = await _context.Reviews.AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new ReviewResponseDto
            {
                Id = r.Id,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt,
                BookingId = r.BookingId,
                ReviewerId = r.ReviewerId,
                ReviewerName = $"{r.Reviewer.Name} {r.Reviewer.Surname}",
                PropertyId = r.PropertyId,
                PropertyTitle = r.Property.Title
            })
            .FirstOrDefaultAsync();

        return review == null ? NotFound(new { message = $"Review {id} was not found." }) : Ok(review);
    }

    [HttpPut("{id}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReviewResponseDto>> UpdateReview(int id, [FromBody] CreateReviewDto dto)
    {
        if (id <= 0)
            return BadRequest(new { message = "Review ID must be a positive integer." });

        var callerId = User.GetUserId();
        if (!callerId.HasValue)
            return Unauthorized(new { message = "Invalid token claims." });

        if (dto.Rating < 1 || dto.Rating > 5)
            return BadRequest(new { message = "Rating must be between 1 and 5." });

        var review = await _context.Reviews
            .Include(r => r.Reviewer)
            .Include(r => r.Property)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (review == null)
            return NotFound(new { message = $"Review {id} was not found." });

        if (!User.IsAdmin() && review.ReviewerId != callerId.Value)
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "Only the original reviewer can edit this review." });

        review.Rating = dto.Rating;
        review.Comment = dto.Comment.Trim();
        await _context.SaveChangesAsync();

        return Ok(new ReviewResponseDto
        {
            Id = review.Id,
            Rating = review.Rating,
            Comment = review.Comment,
            CreatedAt = review.CreatedAt,
            BookingId = review.BookingId,
            ReviewerId = review.ReviewerId,
            ReviewerName = $"{review.Reviewer.Name} {review.Reviewer.Surname}",
            PropertyId = review.PropertyId,
            PropertyTitle = review.Property.Title
        });
    }
}