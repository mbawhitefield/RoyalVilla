using Asp.Versioning;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyalVilla_API.Data;
using RoyalVilla_API.Models;
using RoyalVilla_API.Models.DTO;

namespace RoyalVilla_API.Controllers.v2;

[Route("api/v{version:apiVersion}/villa-amenities")]
[ApiVersion("2.0")]
[ApiController]
public class VillaAmenitiesController : ControllerBase
{

    private readonly ApplicationDbContext _db;
    private readonly IMapper _mapper;
    public VillaAmenitiesController(ApplicationDbContext db, IMapper mapper)
    {
        _db = db;
        _mapper = mapper;
    }

    [HttpGet]
    //[Authorize(Roles ="Admin")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<VillaAmenitiesDTO>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<ActionResult<ApiResponse<IEnumerable<VillaAmenitiesDTO>>>> GetVillaAmenities()
    {
        var villas = await _db.VillaAmenities.ToListAsync();
        var dtoResponseVillaAmenities = _mapper.Map<List<VillaAmenitiesDTO>>(villas);
        var response = ApiResponse<IEnumerable<VillaAmenitiesDTO>>.Ok(dtoResponseVillaAmenities, "Villa Amenities retrieved successfully");
        return Ok(response);
    }

    [HttpGet("{id:int}")]
    //[Authorize(Roles = "Customer,Admin")]
    [ProducesResponseType(typeof(ApiResponse<VillaAmenitiesDTO>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]

    public async Task<ActionResult<ApiResponse<VillaAmenitiesDTO>>> GetVillaAmenitiesById(int id)
    {
        try
        {
            if (id <= 0)
            {
                return NotFound(ApiResponse<object>.NotFound("VillaAmenities ID must be greater than 0"));

            }
            var villaAmenities = await _db.VillaAmenities.FirstOrDefaultAsync(v => v.Id == id);
            if (villaAmenities == null)
            {
                return NotFound(ApiResponse<object>.NotFound($"VillaAmenities with ID {id} not found."));
            }
            return Ok(ApiResponse<VillaAmenitiesDTO>.Ok(_mapper.Map<VillaAmenitiesDTO>(villaAmenities), "Response retrieved successfully"));


        }
        catch (Exception ex)
        {
            var errorResponse = ApiResponse<object>.Error(500, "An error occured while creating the villa", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, errorResponse);
        }

    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<VillaAmenitiesDTO>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<VillaAmenitiesDTO>>> CreateVillaAmenities(VillaAmenitiesCreateDTO villaAmenitiesDTO)
    {
        try
        {
            if (villaAmenitiesDTO == null)
            {
                return BadRequest(ApiResponse<object>.BadRequest("VillaAmenities data is null"));

            }
            var villaExisits = await _db.Villa.FirstOrDefaultAsync(u => u.Id == villaAmenitiesDTO.VillaId);
            if (villaExisits == null)
            {
                return Conflict(ApiResponse<object>.Conflict($"A villa with the id '{villaAmenitiesDTO.VillaId}' does not exists"));

            }

            VillaAmenities villaAmenities = _mapper.Map<VillaAmenities>(villaAmenitiesDTO);
            villaAmenities.CreatedDate = DateTime.Now;
            await _db.VillaAmenities.AddAsync(villaAmenities);
            await _db.SaveChangesAsync();
            var response = ApiResponse<VillaAmenitiesDTO>.CreatedAt(_mapper.Map<VillaAmenitiesDTO>(villaAmenities), "VillaAmenities created successfully");
            return CreatedAtAction(nameof(CreateVillaAmenities), new { id = villaAmenities.Id }, response);

        }
        catch (Exception ex)
        {
            var errorResponse = ApiResponse<object>.Error(500, "An error occured while creating the villa amenites", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, errorResponse);
        }

    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<VillaAmenitiesDTO>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<VillaAmenitiesDTO>>> UpdateVillaAmenities(int id, VillaAmenitiesUpdateDTO villaAmenitiesDTO)
    {
        try
        {
            if (villaAmenitiesDTO == null)
            {
                return BadRequest(ApiResponse<object>.BadRequest("VillaAmenities data is null"));


            }
            if (id != villaAmenitiesDTO.Id)
            {
                return BadRequest(ApiResponse<object>.BadRequest("ID in the URL does not match ID in the body."));

            }

            var villaExisits = await _db.Villa.FirstOrDefaultAsync(u => u.Id == villaAmenitiesDTO.VillaId);
            if (villaExisits == null)
            {
                return Conflict(ApiResponse<object>.Conflict($"A villa with the id '{villaAmenitiesDTO.VillaId}' does not exists"));

            }

            var existingVillaAmenities = await _db.VillaAmenities.FirstOrDefaultAsync(u => u.Id == id);

            if (existingVillaAmenities == null)
            {
                return NotFound(ApiResponse<object>.NotFound($"VillaAmenities with ID {id} not found."));


            }



            _mapper.Map(villaAmenitiesDTO, existingVillaAmenities);
            existingVillaAmenities.UpdatedDate = DateTime.Now;

            await _db.SaveChangesAsync();
            var response = ApiResponse<VillaAmenitiesDTO>.Ok(_mapper.Map<VillaAmenitiesDTO>(existingVillaAmenities), "VillaAmenities updated successfully");
            return Ok(response);

        }
        catch (Exception ex)
        {
            var errorResponse = ApiResponse<object>.Error(500, "An error occured while creating the villa amenities", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, errorResponse);
        }

    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]

    public async Task<ActionResult<ApiResponse<object>>> DeleteVillaAmenities(int id)
    {
        try
        {


            var existingVillaAmenities = await _db.VillaAmenities.FirstOrDefaultAsync(u => u.Id == id);

            if (existingVillaAmenities == null)
            {
                return NotFound($"VillaAmenities with ID {id} not found.");
            }
            _db.VillaAmenities.Remove(existingVillaAmenities);

            await _db.SaveChangesAsync();
            var response = ApiResponse<object>.NoContent("VillaAmenities deleted successfully!");
            return Ok(response);

        }
        catch (Exception ex)
        {
            var errorResponse = ApiResponse<object>.Error(500, "An error occured while creating the villa Amenities", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, errorResponse);
        }

    }


}
