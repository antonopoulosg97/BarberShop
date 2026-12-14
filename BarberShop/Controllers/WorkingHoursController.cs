using BarberShop.DTO;
using BarberShop.Services;
using Microsoft.AspNetCore.Mvc;

namespace BarberShop.Controllers
{
    [ApiController]
    [Route("api/v1/barbers/{barberId:guid}/working-hours")]
    public class WorkingHoursController : ControllerBase
    {
        private readonly IWorkingHoursService _workingHoursService;

        public WorkingHoursController(IWorkingHoursService workingHoursService)
        {
            _workingHoursService = workingHoursService;
        }

        /// <summary>
        /// Gets a barber's weekly working hours, sorted by day.
        /// </summary>
        /// <param name="barberId">The barber id.</param>
        /// <returns>The barber's working hours.</returns>
        /// <response code="200">Returns the working hours (an empty list if none are set).</response>
        /// <response code="404">If the barber does not exist or has been deleted.</response>
        [HttpGet]
        [ProducesResponseType(typeof(List<WorkingHoursReadDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<WorkingHoursReadDTO>>> GetAllWorkingHours(Guid barberId)
        {
            var wh = await _workingHoursService.GetAllAsync(barberId);
            return Ok(wh);
        }

        /// <summary>
        /// Gets one day of a barber's working hours by its id.
        /// </summary>
        /// <param name="barberId">The barber id.</param>
        /// <param name="id">The working hours id.</param>
        /// <returns>The working hours.</returns>
        /// <response code="200">Returns the working hours.</response>
        /// <response code="404">If the barber or the working hours do not exist, or the working hours belong to another barber.</response>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(WorkingHoursReadDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<WorkingHoursReadDTO>> GetWorkingHoursById(Guid barberId, Guid id)
        {
            var wh = await _workingHoursService.GetByIdAsync(barberId, id);
            return Ok(wh);
        }

        /// <summary>
        /// Adds a barber's working hours for one day of the week.
        /// </summary>
        /// <param name="barberId">The barber id.</param>
        /// <param name="dto">The day of the week and the start and end time (on the 15-minute grid, within shop hours).</param>
        /// <returns>The created working hours.</returns>
        /// <response code="201">Returns the created working hours and their location.</response>
        /// <response code="400">If the times are invalid, not on the 15-minute grid, outside shop hours, or the shop is closed that day.</response>
        /// <response code="404">If the barber does not exist or has been deleted.</response>
        /// <response code="409">If the barber already has working hours on that day.</response>
        [HttpPost]
        [ProducesResponseType(typeof(WorkingHoursReadDTO), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<WorkingHoursReadDTO>> CreateWorkingHours(Guid barberId, WorkingHoursUpsertDTO dto)
        {
            var wh = await _workingHoursService.CreateAsync(barberId, dto);
            return CreatedAtAction(nameof(GetWorkingHoursById), new { barberId, id = wh.Id }, wh);
        }

        /// <summary>
        /// Replaces a barber's working hours. Existing appointments are kept; only new bookings follow the new hours.
        /// </summary>
        /// <param name="barberId">The barber id.</param>
        /// <param name="id">The working hours id.</param>
        /// <param name="dto">The new day of the week and start and end time.</param>
        /// <returns>The updated working hours.</returns>
        /// <response code="200">Returns the updated working hours.</response>
        /// <response code="400">If the times are invalid, not on the 15-minute grid, outside shop hours, or the shop is closed that day.</response>
        /// <response code="404">If the barber or the working hours do not exist, or the working hours belong to another barber.</response>
        /// <response code="409">If the barber already has working hours on the new day.</response>
        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(WorkingHoursReadDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<WorkingHoursReadDTO>> UpdateWorkingHours(Guid barberId, Guid id, WorkingHoursUpsertDTO dto)
        {
            var wh = await _workingHoursService.UpdateAsync(barberId, id, dto);
            return Ok(wh);
        }

        /// <summary>
        /// Deletes a barber's working hours for one day. Existing appointments are kept; no new bookings are possible on that day.
        /// </summary>
        /// <param name="barberId">The barber id.</param>
        /// <param name="id">The working hours id.</param>
        /// <response code="204">The working hours were deleted.</response>
        /// <response code="404">If the barber or the working hours do not exist, or the working hours belong to another barber.</response>
        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult> DeleteWorkingHours(Guid barberId, Guid id)
        {
            await _workingHoursService.DeleteAsync(barberId, id);
            return NoContent();
        }
    }
}
