using BarberShop.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace BarberShop.Controllers
{
    [ApiController]
    [Route("api/v1/barbers/{barberId:guid}/available-slots")]
    public class AvailabilitiesController : ControllerBase
    {
        private readonly IAvailabilityService _availabilityService;

        public AvailabilitiesController(IAvailabilityService availabilityService)
        {
            _availabilityService = availabilityService;
        }

        /// <summary>
        /// Gets the start times that can be booked for a barber, a date and a treatment.
        /// </summary>
        /// <param name="barberId">The barber id.</param>
        /// <param name="date">The date (yyyy-MM-dd). It must be within the booking window.</param>
        /// <param name="treatmentId">The treatment id. Its duration decides how many consecutive free 15-minute slots are needed.</param>
        /// <returns>The available start times in Greek local time, sorted.</returns>
        /// <response code="200">Returns the available start times (an empty list on holidays, time off or days without working hours).</response>
        /// <response code="400">If a parameter is missing, the date is outside the booking window, or the barber does not offer the treatment.</response>
        /// <response code="404">If the barber or the treatment does not exist or has been deleted.</response>
        [HttpGet]
        [ProducesResponseType(typeof(List<DateTime>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<DateTime>>> GetAvailableSlots
            (
            Guid barberId, 
            [FromQuery, BindRequired] DateOnly date,
            [FromQuery, BindRequired] Guid treatmentId
            )
        {
            var list = await _availabilityService.GetAvailableSlotsAsync(barberId, date, treatmentId);
            return Ok(list);
        }
    }
}
