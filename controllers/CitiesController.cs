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
public class CitiesController : ControllerBase
{
    private readonly AppDbContext _context;

    public CitiesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResultDto<CityResponseDto>>> GetCities(
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
            return BadRequest(new { message = "Page must be >= 1 and pageSize must be between 1 and 100." });

        var query = _context.Cities.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(c => c.Name.ToLower().Contains(term) || c.Country.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderBy(c => c.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CityResponseDto { Id = c.Id, Name = c.Name, Country = c.Country })
            .ToListAsync();

        return Ok(new PagedResultDto<CityResponseDto>
        {
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize),
            Items = items
        });
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CityResponseDto>> GetCity(int id)
    {
        var city = await _context.Cities
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CityResponseDto
            {
                Id = c.Id,
                Name = c.Name,
                Country = c.Country
            })
            .FirstOrDefaultAsync();

        if (city == null)
        {
            return NotFound(new { message = $"City with ID {id} was not found." });
        }

        return Ok(city);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CityResponseDto>> CreateCity([FromBody] CreateCityDto dto)
    {
        var callerId = User.GetUserId();
        if (!callerId.HasValue)
            return Unauthorized(new { message = "Invalid token claims." });

        if (!User.IsAdmin())
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "Only admins can add cities." });

        if (dto == null || string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Country))
        {
            return BadRequest(new { message = "City name and country are required." });
        }

        var normalizedName = dto.Name.Trim().ToLower();
        var normalizedCountry = dto.Country.Trim().ToLower();

        var exists = await _context.Cities
            .AnyAsync(c => c.Name.ToLower() == normalizedName &&
                           c.Country.ToLower() == normalizedCountry);
        if (exists)
        {
            return Conflict(new { message = $"A city named '{dto.Name.Trim()}' in '{dto.Country.Trim()}' already exists." });
        }

        var city = new City
        {
            Name = dto.Name.Trim(),
            Country = dto.Country.Trim()
        };

        _context.Cities.Add(city);
        await _context.SaveChangesAsync();

        var response = new CityResponseDto
        {
            Id = city.Id,
            Name = city.Name,
            Country = city.Country,
            PropertyCount = 0
        };

        return CreatedAtAction(nameof(GetCity), new { id = city.Id }, response);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CityResponseDto>> UpdateCity(int id, [FromBody] CreateCityDto dto)
    {
        if (id <= 0)
            return BadRequest(new { message = "City ID must be a positive integer." });

        var callerId = User.GetUserId();
        if (!callerId.HasValue)
            return Unauthorized(new { message = "Invalid token claims." });

        if (!User.IsAdmin())
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "Only admins can update cities." });

        if (dto == null || string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Country))
            return BadRequest(new { message = "Name and country are required." });

        var city = await _context.Cities.FindAsync(id);
        if (city == null)
            return NotFound(new { message = $"City with ID {id} was not found." });

        var normalizedName = dto.Name.Trim().ToLower();
        var normalizedCountry = dto.Country.Trim().ToLower();

        var duplicate = await _context.Cities
            .AnyAsync(c => c.Id != id &&
                           c.Name.ToLower() == normalizedName &&
                           c.Country.ToLower() == normalizedCountry);
        if (duplicate)
            return Conflict(new { message = $"A city named '{dto.Name.Trim()}' in '{dto.Country.Trim()}' already exists." });

        city.Name = dto.Name.Trim();
        city.Country = dto.Country.Trim();
        await _context.SaveChangesAsync();

        return Ok(new CityResponseDto { Id = city.Id, Name = city.Name, Country = city.Country });
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteCity(int id)
    {
        if (id <= 0)
            return BadRequest(new { message = "City ID must be a positive integer." });

        var callerId = User.GetUserId();
        if (!callerId.HasValue)
            return Unauthorized(new { message = "Invalid token claims." });

        if (!User.IsAdmin())
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "Only admins can delete cities." });

        var city = await _context.Cities.FindAsync(id);
        if (city == null)
            return NotFound(new { message = $"City with ID {id} was not found." });

        var hasProperties = await _context.Properties.AnyAsync(p => p.CityId == id);
        if (hasProperties)
            return Conflict(new { message = $"Cannot delete city '{city.Name}' because it still has properties assigned to it." });

        _context.Cities.Remove(city);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(new { message = $"Cannot delete city '{city.Name}' because related records still reference it." });
        }

        return NoContent();
    }
}