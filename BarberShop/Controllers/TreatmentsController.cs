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

        /// <summary>
        /// Gets a treatment by its id.
        /// </summary>
        /// <param name="id">The treatment id.</param>
        /// <returns>The treatment.</returns>
        /// <response code="200">Returns the treatment.</response>
        /// <response code="404">If the treatment does not exist or has been deleted.</response>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(TreatmentReadDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<TreatmentReadDTO>> GetTreatmentById(Guid id)
        {
            var treatment = await _treatmentService.GetByIdAsync(id);
            return Ok(treatment);
        }

        /// <summary>
        /// Gets all treatments that are not deleted.
        /// </summary>
        /// <returns>The list of treatments.</returns>
        /// <response code="200">Returns the treatments (an empty list if there are none).</response>
        [HttpGet]
        [ProducesResponseType(typeof(List<TreatmentReadDTO>), StatusCodes.Status200OK)]
        public async Task<ActionResult<List<TreatmentReadDTO>>> GetAllTreatments()
        {
            var list = await _treatmentService.GetAllAsync();
            return Ok(list);
        }

        /// <summary>
        /// Creates a treatment.
        /// </summary>
        /// <param name="dto">The treatment's name, description, price and duration. The duration must be a multiple of 15 minutes.</param>
        /// <returns>The created treatment.</returns>
        /// <response code="201">Returns the created treatment and its location.</response>
        /// <response code="400">If the data is invalid (e.g. the duration is not a multiple of 15 minutes).</response>
        [HttpPost]
        [ProducesResponseType(typeof(TreatmentReadDTO), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<TreatmentReadDTO>> CreateTreatment(TreatmentUpsertDTO dto)
        {
            var treatment = await _treatmentService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetTreatmentById), new { id = treatment.Id }, treatment);
        }

        /// <summary>
        /// Replaces all fields of a treatment. Existing appointments keep their original times.
        /// </summary>
        /// <param name="id">The treatment id.</param>
        /// <param name="dto">The new name, description, price and duration.</param>
        /// <returns>The updated treatment.</returns>
        /// <response code="200">Returns the updated treatment.</response>
        /// <response code="400">If the data is invalid.</response>
        /// <response code="404">If the treatment does not exist or has been deleted.</response>
        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(TreatmentReadDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<TreatmentReadDTO>> UpdateTreatment(Guid id, TreatmentUpsertDTO dto)
        {
            var treatment = await _treatmentService.UpdateAsync(id, dto);
            return Ok(treatment);
        }

        /// <summary>
        /// Deletes a treatment (soft delete). Existing appointments are not affected.
        /// </summary>
        /// <param name="id">The treatment id.</param>
        /// <response code="204">The treatment was deleted.</response>
        /// <response code="404">If the treatment does not exist or has already been deleted.</response>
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
