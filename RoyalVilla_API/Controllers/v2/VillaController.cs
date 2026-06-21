using Asp.Versioning;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyalVilla_API.Data;
using RoyalVilla_API.Models;
using RoyalVilla_API.Models.DTO;
using RoyalVilla_API.Services.IServices;

namespace RoyalVilla_API.Controllers.v2;

[Route("api/v{version:apiVersion}/villa")]
[ApiVersion("2.0")]


[ApiController]
public class VillaController : ControllerBase
{

    private readonly ApplicationDbContext _db;
    private readonly IImageService _imageService;
    private readonly IMapper _mapper;
    public VillaController(ApplicationDbContext db, IMapper mapper, IImageService imageService)
    {
        _db = db;
        _imageService = imageService;
        _mapper = mapper;
    }

    [HttpGet]
    //[Authorize(Roles ="Admin")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<VillaDTO>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<ActionResult<ApiResponse<IEnumerable<VillaDTO>>>> GetVillas([FromQuery] string? filterBy,
        [FromQuery] string? filterQuery, [FromQuery] string? sortBy, [FromQuery] string? sortOrder = "asc", [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;
        if (pageSize > 100) pageSize = 100;

        //filter logic
        var villasQuery = _db.Villa.AsQueryable();
        if (!string.IsNullOrEmpty(filterBy) && !string.IsNullOrEmpty(filterQuery))
        {
            switch (filterBy.ToLower())
            {
                case "name":
                    villasQuery = villasQuery.Where(u => u.Name.ToLower().Contains(filterQuery.ToLower()));
                    break;
                case "details":
                    villasQuery = villasQuery.Where(u => u.Details.ToLower().Contains(filterQuery.ToLower()));
                    break;
                case "rate":
                    if (double.TryParse(filterQuery, out double rate))
                    {
                        villasQuery = villasQuery.Where(u => u.Rate == rate);
                    }
                    break;
                case "minrate":
                    if (double.TryParse(filterQuery, out double minrate))
                    {
                        villasQuery = villasQuery.Where(u => u.Rate >= minrate);
                    }
                    break;
                case "maxrate":
                    if (double.TryParse(filterQuery, out double maxrate))
                    {
                        villasQuery = villasQuery.Where(u => u.Rate <= maxrate);
                    }
                    break;
                case "occupancy":
                    if (int.TryParse(filterQuery, out int occupancy))
                    {
                        villasQuery = villasQuery.Where(u => u.Occupancy == occupancy);
                    }
                    break;

                default:
                    return BadRequest(ApiResponse<object>.BadRequest("Invalid filterBy parameter."));
            }

        }

        //sorting logic
        if (!string.IsNullOrEmpty(sortBy))
        {
            var isDescending = sortOrder?.ToLower() == "desc";

            villasQuery = sortBy.ToLower() switch
            {
                "name" => isDescending ? villasQuery.OrderByDescending(u => u.Name) : villasQuery.OrderBy(u => u.Name),
                "rate" => isDescending ? villasQuery.OrderByDescending(u => u.Rate) : villasQuery.OrderBy(u => u.Rate),
                "occupancy" => isDescending ? villasQuery.OrderByDescending(u => u.Occupancy) : villasQuery.OrderBy(u => u.Occupancy),
                "sqft" => isDescending ? villasQuery.OrderByDescending(u => u.Sqft) : villasQuery.OrderBy(u => u.Sqft),
                "id" => isDescending ? villasQuery.OrderByDescending(u => u.Id) : villasQuery.OrderBy(u => u.Id),
                _ => villasQuery.OrderBy(u => u.Id), // Default sorting by Id if sortBy is not recognized

            };
        }
        else
        {
            villasQuery = villasQuery.OrderBy(u => u.Id); // Default sorting by Id if sortBy is not provided
        }

        //pagination logic
        var skip = (page - 1) * pageSize;

        var totalCount = await villasQuery.CountAsync();
        var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);
        var villas = await villasQuery.Skip(skip).Take(pageSize).ToListAsync();
        var dtoResponseVilla = _mapper.Map<List<VillaDTO>>(villas);


        var messageBuilder = new System.Text.StringBuilder();
        messageBuilder.Append($"Page {page} of {totalPages}. Total items: {dtoResponseVilla.Count} villa(s). Total count: {totalCount}");

        if (!string.IsNullOrEmpty(filterBy) && !string.IsNullOrEmpty(filterQuery))
        {
            messageBuilder.Append($". Filtered by {filterBy} with query '{filterQuery}'");
        }
        if (!string.IsNullOrEmpty(sortBy))
        {
            messageBuilder.Append($". Sorted {sortBy} '{sortOrder?.ToLower() ?? "asc"}'");
        }

        Response.Headers.Append("X-Pagination-CurrentPage", page.ToString());
        Response.Headers.Append("X-Pagination-PageSize", pageSize.ToString());
        Response.Headers.Append("X-Pagination-TotalCount", totalCount.ToString());
        Response.Headers.Append("X-Pagination-TotalPages", totalPages.ToString());

        var response = ApiResponse<IEnumerable<VillaDTO>>.Ok(dtoResponseVilla, messageBuilder.ToString());
        return Ok(response);
    }

    [HttpGet("{id:int}")]
    //[Authorize(Roles = "Customer,Admin")]
    [ProducesResponseType(typeof(ApiResponse<VillaDTO>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]

    public async Task<ActionResult<ApiResponse<VillaDTO>>> GetVillaById(int id)
    {
        try
        {
            if (id <= 0)
            {
                return NotFound(ApiResponse<object>.NotFound("Villa ID must be greater than 0"));

            }
            var villa = await _db.Villa.FirstOrDefaultAsync(v => v.Id == id);
            if (villa == null)
            {
                return NotFound(ApiResponse<object>.NotFound($"Villa with ID {id} not found."));
            }
            return Ok(ApiResponse<VillaDTO>.Ok(_mapper.Map<VillaDTO>(villa), "Response retrieved successfully"));


        }
        catch (Exception ex)
        {
            var errorResponse = ApiResponse<object>.Error(500, "An error occured while creating the villa", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, errorResponse);
        }

    }

    [HttpPost]
    [AllowAnonymous]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ApiResponse<VillaDTO>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<VillaDTO>>> CreateVilla([FromForm] VillaCreateDTO villaDTO)
    {
        try
        {
            if (villaDTO == null)
            {
                return BadRequest(ApiResponse<object>.BadRequest("Villa data is null"));

            }
            var duplicateVilla = await _db.Villa.FirstOrDefaultAsync(u => u.Name.ToLower() == villaDTO.Name.ToLower());
            if (duplicateVilla != null)
            {
                return Conflict(ApiResponse<object>.Conflict($"A villa with the name '{villaDTO.Name}' already exists"));

            }

            Villa villa = _mapper.Map<Villa>(villaDTO);



            if (villaDTO.Image != null)
            {
                if (!_imageService.validateImage(villaDTO.Image))
                {
                    return BadRequest(ApiResponse<object>.BadRequest("Invalid image file."));
                }
                villa.ImageUrl = await _imageService.UploadImageAsync(villaDTO.Image);

            }

            await _db.Villa.AddAsync(villa);
            await _db.SaveChangesAsync();
            var response = ApiResponse<VillaDTO>.CreatedAt(_mapper.Map<VillaDTO>(villa), "Villa created successfully");
            return CreatedAtAction(nameof(GetVillaById), new { id = villa.Id }, response);

        }
        catch (Exception ex)
        {
            var errorResponse = ApiResponse<object>.Error(500, "An error occured while creating the villa", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, errorResponse);
        }

    }

    [HttpPut("{id:int}")]
    [AllowAnonymous]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ApiResponse<VillaDTO>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<VillaDTO>>> UpdateVilla(int id, [FromForm] VillaUpdateDTO villaDTO)
    {
        try
        {
            if (villaDTO == null)
            {
                return BadRequest(ApiResponse<object>.BadRequest("Villa data is null"));


            }
            if (id != villaDTO.Id)
            {
                return BadRequest(ApiResponse<object>.BadRequest("ID in the URL does not match ID in the body."));

            }

            if (villaDTO.Image != null && !_imageService.validateImage(villaDTO.Image))
            {
                return BadRequest(ApiResponse<object>.BadRequest("Invalid image file."));
            }
            var existingVilla = await _db.Villa.FirstOrDefaultAsync(u => u.Id == id);

            if (existingVilla == null)
            {
                return NotFound(ApiResponse<object>.NotFound($"Villa with ID {id} not found."));


            }

            var duplicateVilla = await _db.Villa.FirstOrDefaultAsync(u => u.Name.ToLower() == villaDTO.Name.ToLower() && u.Id != id);
            if (duplicateVilla != null)
            {
                return Conflict(ApiResponse<object>.Conflict($"A villa with the name '{villaDTO.Name}' already exists"));


            }

            var oldImageUrl = existingVilla.ImageUrl;

            _mapper.Map(villaDTO, existingVilla);
            existingVilla.UpdatedDate = DateTime.Now;

            if (villaDTO.Image != null)
            {
                existingVilla.ImageUrl = await _imageService.UploadImageAsync(villaDTO.Image);
                villaDTO.ImageUrl = existingVilla.ImageUrl;

                if (!string.IsNullOrEmpty(oldImageUrl) && oldImageUrl != existingVilla.ImageUrl)
                {
                    await _imageService.DeleteImageAsync(oldImageUrl);
                }
            }

            await _db.SaveChangesAsync();
            return Ok(ApiResponse<VillaDTO>.Ok(_mapper.Map<VillaDTO>(villaDTO), "Villa updated successfully"));

        }
        catch (Exception ex)
        {
            var errorResponse = ApiResponse<object>.Error(500, "An error occured while updating the villa", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, errorResponse);
        }

    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]

    public async Task<ActionResult<ApiResponse<object>>> DeleteVilla(int id)
    {
        try
        {


            var existingVilla = await _db.Villa.FirstOrDefaultAsync(u => u.Id == id);

            if (existingVilla == null)
            {
                return NotFound($"Villa with ID {id} not found.");
            }


            if (!string.IsNullOrEmpty(existingVilla.ImageUrl))
            {
                await _imageService.DeleteImageAsync(existingVilla.ImageUrl);
            }

            _db.Villa.Remove(existingVilla);

            await _db.SaveChangesAsync();
            var response = ApiResponse<object>.NoContent("Villa deleted successfully!");
            return Ok(response);

        }
        catch (Exception ex)
        {
            var errorResponse = ApiResponse<object>.Error(500, "An error occured while deleting the villa", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, errorResponse);
        }

    }


}
