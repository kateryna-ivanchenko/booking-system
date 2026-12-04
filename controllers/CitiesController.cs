using booking_system.data;
using booking_system.dto;
using booking_system.models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace booking_system.controllers;
[ApiController]
[Route("api/[controller]")]
public class CitiesController: ControllerBase
{
    private readonly AppDbContext _context;

    public CitiesController(AppDbContext _context)
    {
        this._context = _context;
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
            .Where(c => c.Id == id)
            .Select(c => new CityResponseDto
            {
                Id = c.Id,
                Name = c.Name,
                Country = c.Country,
                // PropertyCount = c.Properties.Count
            })
            .FirstOrDefaultAsync();

        if (city == null)
        {
            return this.NotFound(new { message = $"City with ID {id} was not found." });
        }

        return this.Ok(city);
    }
    
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CityResponseDto>> CreateCity([FromBody] CreateCityDto dto)
    {
        // Error Handling: Input validation
        if (dto == null || string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Country))
        {
            return this.BadRequest(new { message = "City name and country are required." });
        }

        // Error Handling: Check for duplicate city in same country
        var exists = await _context.Cities
            .AnyAsync(c => c.Name.ToLower() == dto.Name.ToLower() && 
                           c.Country.ToLower() == dto.Country.ToLower());
        if (exists)
        {
            return this.Conflict(new { message = $"A city named '{dto.Name}' in '{dto.Country}' already exists." });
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

        // Returns 201 Created with Location header pointing to GetCity
        return this.CreatedAtAction(nameof(GetCity), new { id = city.Id }, response);
    }
    
    // 4. Update city (PUT)
    [HttpPut("{id:int}")]
    public async Task<ActionResult<CityResponseDto>> UpdateCity(int id, [FromBody] CreateCityDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Country))
            return BadRequest(new { message = "Name and country are required." });

        var city = await _context.Cities.FindAsync(id);
        if (city == null)
            return NotFound(new { message = $"City with ID {id} was not found." });

        city.Name = dto.Name.Trim();
        city.Country = dto.Country.Trim();
        await _context.SaveChangesAsync();

        return Ok(new CityResponseDto { Id = city.Id, Name = city.Name, Country = city.Country });
    }
    
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteCity(int id)
    {
        if (id <= 0)
            return BadRequest(new { message = "City ID must be a positive integer." });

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