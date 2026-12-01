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

        [HttpGet]
        [ProducesResponseType(typeof(List<WorkingHoursReadDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<WorkingHoursReadDTO>>> GetAllWorkingHours(Guid barberId)
        {
            var wh = await _workingHoursService.GetAllAsync(barberId);
            return Ok(wh);
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(WorkingHoursReadDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<WorkingHoursReadDTO>> GetWorkingHoursById(Guid barberId, Guid id)
        {
            var wh = await _workingHoursService.GetByIdAsync(barberId, id);
            return Ok(wh);
        }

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
