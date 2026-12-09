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
public class PropertiesController : ControllerBase
{
    private readonly AppDbContext _context;

    public PropertiesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public Task<ActionResult<PagedResultDto<PropertyResponseDto>>> GetProperties(
        [FromQuery] int? cityId,
        [FromQuery] int? ownerId,
        [FromQuery] decimal? maxPrice,
        [FromQuery] int? minGuests,
        [FromQuery] bool includeUnapproved = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
        => BuildPagedPropertiesAsync(cityId, ownerId, maxPrice, minGuests, includeUnapproved, page, pageSize);

    [HttpGet("~/api/cities/{cityId}/properties")]
    public async Task<ActionResult<PagedResultDto<PropertyResponseDto>>> GetCityProperties(
        int cityId,
        [FromQuery] decimal? maxPrice,
        [FromQuery] int? minGuests,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        if (cityId <= 0)
            return BadRequest(new { message = "City ID must be a positive integer." });

        if (!await _context.Cities.AnyAsync(c => c.Id == cityId))
            return NotFound(new { message = $"City with ID {cityId} was not found." });

        return await BuildPagedPropertiesAsync(cityId, null, maxPrice, minGuests, false, page, pageSize);
    }

    [HttpGet("~/api/users/{ownerId}/properties")]
    public async Task<ActionResult<PagedResultDto<PropertyResponseDto>>> GetOwnerProperties(
        int ownerId,
        [FromQuery] decimal? maxPrice,
        [FromQuery] int? minGuests,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        if (ownerId <= 0)
            return BadRequest(new { message = "Owner ID must be a positive integer." });

        if (!await _context.Users.AnyAsync(u => u.Id == ownerId))
            return NotFound(new { message = $"User with ID {ownerId} was not found." });

        return await BuildPagedPropertiesAsync(null, ownerId, maxPrice, minGuests, true, page, pageSize);
    }

    private async Task<ActionResult<PagedResultDto<PropertyResponseDto>>> BuildPagedPropertiesAsync(
        int? cityId, int? ownerId, decimal? maxPrice, int? minGuests,
        bool includeUnapproved, int page, int pageSize)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
            return BadRequest(new { message = "Page must be >= 1 and pageSize must be between 1 and 100." });

        if (cityId.HasValue && cityId.Value <= 0)
            return BadRequest(new { message = "cityId must be a positive integer." });

        if (ownerId.HasValue && ownerId.Value <= 0)
            return BadRequest(new { message = "ownerId must be a positive integer." });

        if (maxPrice.HasValue && maxPrice.Value <= 0)
            return BadRequest(new { message = "maxPrice must be greater than 0." });

        if (minGuests.HasValue && minGuests.Value <= 0)
            return BadRequest(new { message = "minGuests must be greater than 0." });

        var query = _context.Properties.AsNoTracking().AsQueryable();

        if (!includeUnapproved && !ownerId.HasValue)
            query = query.Where(p => p.IsApproved);

        if (cityId.HasValue)
            query = query.Where(p => p.CityId == cityId.Value);

        if (ownerId.HasValue)
            query = query.Where(p => p.OwnerId == ownerId.Value);

        if (maxPrice.HasValue)
            query = query.Where(p => p.PricePerNight <= maxPrice.Value);

        if (minGuests.HasValue)
            query = query.Where(p => p.MaxGuests >= minGuests.Value);

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderBy(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new PropertyResponseDto
            {
                Id = p.Id,
                Title = p.Title,
                Description = p.Description,
                Address = p.Address,
                PricePerNight = p.PricePerNight,
                MaxGuests = p.MaxGuests,
                IsApproved = p.IsApproved,
                CityId = p.CityId,
                CityName = p.City.Name,
                OwnerId = p.OwnerId,
                OwnerName = $"{p.Owner.Name} {p.Owner.Surname}"
            })
            .ToListAsync();

        return Ok(new PagedResultDto<PropertyResponseDto>
        {
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize),
            Items = items
        });
    }

    [HttpGet("~/api/cities/{cityId}/properties/{id}")]
    public async Task<ActionResult<PropertyResponseDto>> GetPropertyInCity(int cityId, int id)
    {
        if (cityId <= 0 || id <= 0)
            return BadRequest(new { message = "City ID and property ID must be positive integers." });

        var property = await _context.Properties.AsNoTracking()
            .Where(p => p.Id == id && p.CityId == cityId)
            .Select(p => new PropertyResponseDto
            {
                Id = p.Id,
                Title = p.Title,
                Description = p.Description,
                Address = p.Address,
                PricePerNight = p.PricePerNight,
                MaxGuests = p.MaxGuests,
                IsApproved = p.IsApproved,
                CityId = p.CityId,
                CityName = p.City.Name,
                OwnerId = p.OwnerId,
                OwnerName = $"{p.Owner.Name} {p.Owner.Surname}"
            })
            .FirstOrDefaultAsync();

        if (property == null)
            return NotFound(new { message = $"Property {id} was not found in city {cityId}." });

        return Ok(property);
    }

    [HttpGet("~/api/users/{ownerId}/properties/{id}")]
    public async Task<ActionResult<PropertyResponseDto>> GetPropertyForOwner(int ownerId, int id)
    {
        if (ownerId <= 0 || id <= 0)
            return BadRequest(new { message = "Owner ID and property ID must be positive integers." });

        var property = await _context.Properties.AsNoTracking()
            .Where(p => p.Id == id && p.OwnerId == ownerId)
            .Select(p => new PropertyResponseDto
            {
                Id = p.Id,
                Title = p.Title,
                Description = p.Description,
                Address = p.Address,
                PricePerNight = p.PricePerNight,
                MaxGuests = p.MaxGuests,
                IsApproved = p.IsApproved,
                CityId = p.CityId,
                CityName = p.City.Name,
                OwnerId = p.OwnerId,
                OwnerName = $"{p.Owner.Name} {p.Owner.Surname}"
            })
            .FirstOrDefaultAsync();

        if (property == null)
            return NotFound(new { message = $"Property {id} was not found for owner {ownerId}." });

        return Ok(property);
    }

    // View single accommodation details
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PropertyResponseDto>> GetProperty(int id)
    {
        if (id <= 0)
            return BadRequest(new { message = "Property ID must be a positive integer." });

        var property = await _context.Properties
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new PropertyResponseDto
            {
                Id = p.Id,
                Title = p.Title,
                Description = p.Description,
                Address = p.Address,
                PricePerNight = p.PricePerNight,
                MaxGuests = p.MaxGuests,
                IsApproved = p.IsApproved,
                CityId = p.CityId,
                CityName = p.City.Name,
                OwnerId = p.OwnerId,
                OwnerName = $"{p.Owner.Name} {p.Owner.Surname}"
            })
            .FirstOrDefaultAsync();

        if (property == null)
        {
            return NotFound(new { message = $"Property with ID {id} was not found." });
        }

        return Ok(property);
    }

    // Owner: Add new accommodation listing
    [HttpPost]
    [Authorize(Roles = "Owner,Admin")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PropertyResponseDto>> CreateProperty([FromBody] CreatePropertyDto dto)
    {
        var callerId = User.GetUserId();
        if (!callerId.HasValue)
            return Unauthorized(new { message = "Invalid token claims." });

        if (!User.IsAdmin() && !User.IsConfirmedOwner())
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "Owner account must be confirmed by an administrator before creating listings." });

        if (string.IsNullOrWhiteSpace(dto.Title) ||
            string.IsNullOrWhiteSpace(dto.Description) ||
            string.IsNullOrWhiteSpace(dto.Address) ||
            dto.PricePerNight <= 0 ||
            dto.MaxGuests <= 0 ||
            dto.CityId <= 0)
        {
            return BadRequest(new { message = "Title, description, address, cityId, positive pricePerNight, and positive maxGuests are required." });
        }

        var owner = await _context.Users.FindAsync(callerId.Value);
        if (owner == null || (!User.IsAdmin() && owner.Role != "Owner"))
        {
            return BadRequest(new { message = "Valid property owner account is required." });
        }

        if (!User.IsAdmin() && !owner.IsConfirmedOwner)
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "Owner account must be confirmed by an administrator before creating listings." });
        }

        var normalizedAddress = dto.Address.Trim().ToLower();
        var exists = await _context.Properties
            .AnyAsync(p => p.Address.ToLower() == normalizedAddress);
        if (exists)
        {
            return BadRequest(new { message = $"Property with address {dto.Address} already exists." });
        }

        var city = await _context.Cities.FindAsync(dto.CityId);
        if (city == null)
        {
            return BadRequest(new { message = $"City with ID {dto.CityId} does not exist." });
        }

        var property = new Property
        {
            Title = dto.Title.Trim(),
            Description = dto.Description.Trim(),
            Address = dto.Address.Trim(),
            PricePerNight = dto.PricePerNight,
            MaxGuests = dto.MaxGuests,
            CityId = dto.CityId,
            OwnerId = owner.Id,
            IsApproved = false
        };

        _context.Properties.Add(property);
        await _context.SaveChangesAsync();

        var response = new PropertyResponseDto
        {
            Id = property.Id,
            Title = property.Title,
            Description = property.Description,
            Address = property.Address,
            PricePerNight = property.PricePerNight,
            MaxGuests = property.MaxGuests,
            IsApproved = property.IsApproved,
            CityId = city.Id,
            CityName = city.Name,
            OwnerId = owner.Id,
            OwnerName = $"{owner.Name} {owner.Surname}"
        };

        return CreatedAtAction(nameof(GetProperty), new { id = property.Id }, response);
    }

    // Owner: Edit existing accommodation details
    [HttpPut("{id}")]
    [Authorize(Roles = "Owner,Admin")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PropertyResponseDto>> UpdateProperty(int id, [FromBody] UpdatePropertyDto dto)
    {
        if (id <= 0)
            return BadRequest(new { message = "Property ID must be a positive integer." });

        var callerId = User.GetUserId();
        if (!callerId.HasValue)
            return Unauthorized(new { message = "Invalid token claims." });

        if (string.IsNullOrWhiteSpace(dto.Title) ||
            string.IsNullOrWhiteSpace(dto.Description) ||
            string.IsNullOrWhiteSpace(dto.Address) ||
            dto.PricePerNight <= 0 ||
            dto.MaxGuests <= 0 ||
            dto.CityId <= 0)
        {
            return BadRequest(new
            {
                message =
                    "Title, description, address, positive pricePerNight, positive maxGuests, and cityId are all required."
            });
        }

        var property = await _context.Properties
            .Include(p => p.City)
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (property == null)
            return NotFound(new { message = $"Property with ID {id} was not found." });

        if (!User.IsAdmin() && property.OwnerId != callerId.Value)
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "You can only edit your own property listings." });

        var city = await _context.Cities.FindAsync(dto.CityId);
        if (city == null)
            return BadRequest(new { message = $"City with ID {dto.CityId} does not exist." });
        
        var normalizedAddress = dto.Address.Trim().ToLower();
        var duplicate = await _context.Properties
            .AnyAsync(p => p.Id != id &&
                p.Address.ToLower() == normalizedAddress);
        if (duplicate)
        {
            return BadRequest(new { message = $"Property with address {dto.Address} already exists." });
        }

        property.Title = dto.Title.Trim();
        property.Description = dto.Description.Trim();
        property.Address = dto.Address.Trim();
        property.PricePerNight = dto.PricePerNight;
        property.MaxGuests = dto.MaxGuests;
        property.CityId = dto.CityId;

        await _context.SaveChangesAsync();

        return Ok(new PropertyResponseDto
        {
            Id = property.Id,
            Title = property.Title,
            Description = property.Description,
            Address = property.Address,
            PricePerNight = property.PricePerNight,
            MaxGuests = property.MaxGuests,
            IsApproved = property.IsApproved,
            CityId = city.Id,
            CityName = city.Name,
            OwnerId = property.OwnerId,
            OwnerName = $"{property.Owner.Name} {property.Owner.Surname}"
        });
    }

    // Admin: Approve accommodation listing for publication
    [HttpPatch("{id}/approve")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ApproveProperty(int id)
    {
        if (id <= 0)
            return BadRequest(new { message = "Property ID must be a positive integer." });

        var callerId = User.GetUserId();
        if (!callerId.HasValue)
            return Unauthorized(new { message = "Invalid token claims." });

        if (!User.IsAdmin())
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "Only admins can approve property listings." });

        var property = await _context.Properties.FindAsync(id);
        if (property == null)
        {
            return NotFound(new { message = $"Property with ID {id} was not found." });
        }

        property.IsApproved = true;
        await _context.SaveChangesAsync();

        return Ok(new { message = $"Property '{property.Title}' is now approved and published." });
    }

    // Owner / Admin: Remove accommodation listing
    [HttpDelete("{id}")]
    [Authorize(Roles = "Owner,Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteProperty(int id)
    {
        if (id <= 0)
            return BadRequest(new { message = "Property ID must be a positive integer." });

        var callerId = User.GetUserId();
        if (!callerId.HasValue)
            return Unauthorized(new { message = "Invalid token claims." });

        var property = await _context.Properties.FirstOrDefaultAsync(p => p.Id == id);
        if (property == null)
            return NotFound(new { message = $"Property with ID {id} was not found." });

        if (!User.IsAdmin() && property.OwnerId != callerId.Value)
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "You can only delete your own property listings." });

        var bookingIds = await _context.Bookings
            .Where(b => b.PropertyId == id)
            .Select(b => b.Id)
            .ToListAsync();

        var relatedReviews = await _context.Reviews
            .Where(r => bookingIds.Contains(r.BookingId) || r.PropertyId == id)
            .ToListAsync();

        var relatedBookings = await _context.Bookings
            .Where(b => b.PropertyId == id)
            .ToListAsync();

        _context.Reviews.RemoveRange(relatedReviews);
        _context.Bookings.RemoveRange(relatedBookings);
        _context.Properties.Remove(property);

        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpGet("{id}/overview")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPropertyOverview(int id)
    {
        if (id <= 0)
            return BadRequest(new { message = "Property ID must be a positive integer." });

        var overview = await _context.Properties
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new
            {
                PropertyId = p.Id,
                p.Title,
                p.PricePerNight,
                p.MaxGuests,
                p.IsApproved,
                City = new
                {
                    p.City.Id,
                    p.City.Name,
                    p.City.Country
                },
                Owner = new
                {
                    p.Owner.Id,
                    p.Owner.Name,
                    p.Owner.Surname,
                    p.Owner.Role,
                    p.Owner.IsConfirmedOwner
                },
                ReviewsSummary = new
                {
                    TotalReviews = _context.Reviews.Count(r => r.PropertyId == p.Id),
                    AverageRating = _context.Reviews
                        .Where(r => r.PropertyId == p.Id)
                        .Select(r => (double?)r.Rating)
                        .Average() ?? 0.0,
                    RecentReviews = _context.Reviews
                        .Where(r => r.PropertyId == p.Id)
                        .OrderByDescending(r => r.CreatedAt)
                        .Take(5)
                        .Select(r => new { r.Id, r.Rating, r.Comment, r.CreatedAt })
                        .ToList()
                }
            })
            .FirstOrDefaultAsync();

        if (overview == null)
            return NotFound(new { message = $"Property with ID {id} was not found." });

        return Ok(overview);
    }
}