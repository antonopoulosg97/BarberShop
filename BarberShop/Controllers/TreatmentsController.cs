using BarberShop.DTO;
using BarberShop.Services;
using Microsoft.AspNetCore.Mvc;

namespace BarberShop.Controllers
{
    [ApiController]
    [Route("api/v1/treatments")]
    public class TreatmentsController : ControllerBase
    {
        private readonly ITreatmentService _treatmentService;

        public TreatmentsController(ITreatmentService treatmentService)
        {
            _treatmentService = treatmentService;
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(TreatmentReadDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<TreatmentReadDTO>> GetTreatmentById(Guid id)
        {
            var treatment = await _treatmentService.GetByIdAsync(id);
            return Ok(treatment);
        }

        [HttpGet]
        [ProducesResponseType(typeof(List<TreatmentReadDTO>), StatusCodes.Status200OK)]
        public async Task<ActionResult<List<TreatmentReadDTO>>> GetAllTreatments()
        {
            var list = await _treatmentService.GetAllAsync();
            return Ok(list);
        }

        [HttpPost]
        [ProducesResponseType(typeof(TreatmentReadDTO), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<TreatmentReadDTO>> CreateTreatment(TreatmentUpsertDTO dto)
        {
            var treatment = await _treatmentService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetTreatmentById), new { id = treatment.Id }, treatment);
        }

        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(TreatmentReadDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<TreatmentReadDTO>> UpdateTreatment(Guid id, TreatmentUpsertDTO dto)
        {
            var treatment = await _treatmentService.UpdateAsync(id, dto);
            return Ok(treatment);
        }

        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult> DeleteTreatment(Guid id)
        {
            await _treatmentService.DeleteAsync(id);
            return NoContent();
        }
    }
}
