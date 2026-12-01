using BarberShop.DTO;
using BarberShop.Services;
using Microsoft.AspNetCore.Mvc;

namespace BarberShop.Controllers
{
    [ApiController]
    [Route("api/v1/barbers")]
    public class BarbersController : ControllerBase
    {
        private readonly IBarberService _barberService;

        public BarbersController(IBarberService barberService)
        {
            _barberService = barberService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(List<BarberReadDTO>), StatusCodes.Status200OK)]
        public async Task<ActionResult<List<BarberReadDTO>>> GetAllBarbers()
        {
            var barbers = await _barberService.GetAllAsync();
            return Ok(barbers);
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(BarberReadDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<BarberReadDTO>> GetBarberById(Guid id)
        {
            var barber = await _barberService.GetByIdAsync(id);
            return Ok(barber);
        }

        [HttpGet("{barberId:guid}/treatments")]
        [ProducesResponseType(typeof(List<TreatmentReadDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<TreatmentReadDTO>>> GetBarberTreatments(Guid barberId)
        {
            var treatments = await _barberService.GetBarberTreatmentsAsync(barberId);
            return Ok(treatments);
        }

        [HttpPost]
        [ProducesResponseType(typeof(BarberReadDTO), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<BarberReadDTO>> CreateBarber(BarberUpsertDTO dto)
        {
            var barber = await _barberService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetBarberById), new { id = barber.Id }, barber);
        }

        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(BarberReadDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<BarberReadDTO>> UpdateBarber(Guid id, BarberUpsertDTO dto)
        {
            var barber = await _barberService.UpdateAsync(id, dto);
            return Ok(barber);
        }

        [HttpPut("{barberId:guid}/treatments/{treatmentId:guid}")]
        [ProducesResponseType(typeof(List<TreatmentReadDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<List<TreatmentReadDTO>>> AddTreatmentToBarber(Guid barberId, Guid treatmentId)
        {
            var treatments = await _barberService.AddTreatmentToBarberAsync(barberId, treatmentId);
            return Ok(treatments);
        }


        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult> DeleteBarber(Guid id)
        {
            await _barberService.DeleteAsync(id);
            return NoContent();
        }

        [HttpDelete("{barberId:guid}/treatments/{treatmentId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult> RemoveTreatmentFromBarber(Guid barberId, Guid treatmentId)
        {
            await _barberService.RemoveTreatmentFromBarberAsync(barberId, treatmentId);
            return NoContent();
        }

    }
}
