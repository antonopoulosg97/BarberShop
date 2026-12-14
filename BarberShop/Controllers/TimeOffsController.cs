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

        /// <summary>
        /// Gets a barber's time off, sorted by start date.
        /// </summary>
        /// <param name="barberId">The barber id.</param>
        /// <returns>The barber's time off.</returns>
        /// <response code="200">Returns the time off (an empty list if there is none).</response>
        /// <response code="404">If the barber does not exist or has been deleted.</response>
        [HttpGet]
        [ProducesResponseType(typeof(List<TimeOffReadDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<TimeOffReadDTO>>> GetByBarber(Guid barberId)
        {
            var timeOffs = await _timeOffService.GetByBarberAsync(barberId);
            return Ok(timeOffs);
        }

        /// <summary>
        /// Gets one of a barber's time off by its id.
        /// </summary>
        /// <param name="barberId">The barber id.</param>
        /// <param name="id">The time off id.</param>
        /// <returns>The time off.</returns>
        /// <response code="200">Returns the time off.</response>
        /// <response code="404">If the barber or the time off does not exist, or the time off belongs to another barber.</response>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(TimeOffReadDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<TimeOffReadDTO>> GetTimeOffById(Guid barberId, Guid id)
        {
            var timeOff = await _timeOffService.GetByIdAsync(barberId, id);
            return Ok(timeOff);
        }

        /// <summary>
        /// Gets the time off of all barbers for a year.
        /// </summary>
        /// <param name="year">The year (2000–2100). Required.</param>
        /// <param name="sortBy">Optional sort field: StartDate, EndDate or Lastname. Default is StartDate.</param>
        /// <returns>The time off of that year.</returns>
        /// <response code="200">Returns the time off (an empty list if there is none).</response>
        /// <response code="400">If the year is missing or out of range, or sortBy is unknown.</response>
        [HttpGet("/api/v1/time-offs")]
        [ProducesResponseType(typeof(List<TimeOffReadDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<List<TimeOffReadDTO>>> GetAll([FromQuery, BindRequired, Range(2000, 2100)] int year, [FromQuery] TimeOffSortBy? sortBy)
        {
            var timeOffs = await _timeOffService.GetAllAsync(year, sortBy);
            return Ok(timeOffs);
        }

        /// <summary>
        /// Adds whole days of time off for a barber. Cancels the barber's booked appointments on those days and emails the customers of future ones.
        /// </summary>
        /// <param name="barberId">The barber id.</param>
        /// <param name="dto">The start and end date (same year, end on or after start) and an optional reason.</param>
        /// <returns>The created time off.</returns>
        /// <response code="201">Returns the created time off and its location.</response>
        /// <response code="400">If the end date is before the start date, or the dates are in different years.</response>
        /// <response code="404">If the barber does not exist or has been deleted.</response>
        /// <response code="409">If it overlaps another time off of the barber.</response>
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

        /// <summary>
        /// Deletes a time off (soft delete). The days become bookable again; cancelled appointments are not restored.
        /// </summary>
        /// <param name="barberId">The barber id.</param>
        /// <param name="id">The time off id.</param>
        /// <response code="204">The time off was deleted.</response>
        /// <response code="404">If the barber or the time off does not exist, or the time off belongs to another barber.</response>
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
