using BarberShop.DTO;
using BarberShop.Enums;
using BarberShop.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;

namespace BarberShop.Controllers
{
    [ApiController]
    [Route("api/v1/barbers/{barberId:guid}/time-offs")]
    public class TimeOffsController : ControllerBase
    {
        private readonly ITimeOffService _timeOffService;

        public TimeOffsController(ITimeOffService timeOffService)
        {
            _timeOffService = timeOffService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(List<TimeOffReadDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<TimeOffReadDTO>>> GetByBarber(Guid barberId)
        {
            var timeOffs = await _timeOffService.GetByBarberAsync(barberId);
            return Ok(timeOffs);
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(TimeOffReadDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<TimeOffReadDTO>> GetTimeOffById(Guid barberId, Guid id)
        {
            var timeOff = await _timeOffService.GetByIdAsync(barberId, id);
            return Ok(timeOff);
        }

        [HttpGet("/api/v1/time-offs")]
        [ProducesResponseType(typeof(List<TimeOffReadDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<List<TimeOffReadDTO>>> GetAll([FromQuery, BindRequired, Range(2000, 2100)] int year, [FromQuery] TimeOffSortBy? sortBy)
        {
            var timeOffs = await _timeOffService.GetAllAsync(year, sortBy);
            return Ok(timeOffs);
        }

        [HttpPost]
        [ProducesResponseType(typeof(TimeOffReadDTO), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<TimeOffReadDTO>> CreateTimeOff(Guid barberId, TimeOffCreateDTO dto)
        {
            var timeOff = await _timeOffService.CreateAsync(barberId, dto);
            return CreatedAtAction(nameof(GetTimeOffById), new { barberId, id = timeOff.Id }, timeOff);

        }

        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult> DeleteTimeOff(Guid barberId, Guid id)
        {
            await _timeOffService.DeleteAsync(barberId, id);
            return NoContent();
        }


    }
}
