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
