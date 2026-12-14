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

        /// <summary>
        /// Gets all barbers that are not deleted.
        /// </summary>
        /// <returns>The list of barbers.</returns>
        /// <response code="200">Returns the barbers (an empty list if there are none).</response>
        [HttpGet]
        [ProducesResponseType(typeof(List<BarberReadDTO>), StatusCodes.Status200OK)]
        public async Task<ActionResult<List<BarberReadDTO>>> GetAllBarbers()
        {
            var barbers = await _barberService.GetAllAsync();
            return Ok(barbers);
        }

        /// <summary>
        /// Gets a barber by its id.
        /// </summary>
        /// <param name="id">The barber id.</param>
        /// <returns>The barber.</returns>
        /// <response code="200">Returns the barber.</response>
        /// <response code="404">If the barber does not exist or has been deleted.</response>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(BarberReadDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<BarberReadDTO>> GetBarberById(Guid id)
        {
            var barber = await _barberService.GetByIdAsync(id);
            return Ok(barber);
        }

        /// <summary>
        /// Gets the treatments a barber offers. Deleted treatments are not included.
        /// </summary>
        /// <param name="barberId">The barber id.</param>
        /// <returns>The barber's treatments.</returns>
        /// <response code="200">Returns the barber's treatments (an empty list if none are assigned).</response>
        /// <response code="404">If the barber does not exist or has been deleted.</response>
        [HttpGet("{barberId:guid}/treatments")]
        [ProducesResponseType(typeof(List<TreatmentReadDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<TreatmentReadDTO>>> GetBarberTreatments(Guid barberId)
        {
            var treatments = await _barberService.GetBarberTreatmentsAsync(barberId);
            return Ok(treatments);
        }

        /// <summary>
        /// Creates a barber.
        /// </summary>
        /// <param name="dto">The barber's first and last name (2–30 characters each).</param>
        /// <returns>The created barber.</returns>
        /// <response code="201">Returns the created barber and its location.</response>
        /// <response code="400">If the data is invalid.</response>
        [HttpPost]
        [ProducesResponseType(typeof(BarberReadDTO), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<BarberReadDTO>> CreateBarber(BarberUpsertDTO dto)
        {
            var barber = await _barberService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetBarberById), new { id = barber.Id }, barber);
        }

        /// <summary>
        /// Replaces all fields of a barber.
        /// </summary>
        /// <param name="id">The barber id.</param>
        /// <param name="dto">The new first and last name.</param>
        /// <returns>The updated barber.</returns>
        /// <response code="200">Returns the updated barber.</response>
        /// <response code="400">If the data is invalid.</response>
        /// <response code="404">If the barber does not exist or has been deleted.</response>
        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(BarberReadDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<BarberReadDTO>> UpdateBarber(Guid id, BarberUpsertDTO dto)
        {
            var barber = await _barberService.UpdateAsync(id, dto);
            return Ok(barber);
        }

        /// <summary>
        /// Assigns a treatment to a barber, so the barber can be booked for it.
        /// </summary>
        /// <param name="barberId">The barber id.</param>
        /// <param name="treatmentId">The treatment id.</param>
        /// <returns>The barber's treatments after the assignment.</returns>
        /// <response code="200">Returns the barber's updated list of treatments.</response>
        /// <response code="404">If the barber or the treatment does not exist or has been deleted.</response>
        /// <response code="409">If the treatment is already assigned to the barber.</response>
        [HttpPut("{barberId:guid}/treatments/{treatmentId:guid}")]
        [ProducesResponseType(typeof(List<TreatmentReadDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<List<TreatmentReadDTO>>> AddTreatmentToBarber(Guid barberId, Guid treatmentId)
        {
            var treatments = await _barberService.AddTreatmentToBarberAsync(barberId, treatmentId);
            return Ok(treatments);
        }


        /// <summary>
        /// Deletes a barber (soft delete). Existing appointments are not affected.
        /// </summary>
        /// <param name="id">The barber id.</param>
        /// <response code="204">The barber was deleted.</response>
        /// <response code="404">If the barber does not exist or has already been deleted.</response>
        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult> DeleteBarber(Guid id)
        {
            await _barberService.DeleteAsync(id);
            return NoContent();
        }

        /// <summary>
        /// Removes a treatment from a barber. Existing appointments are not affected.
        /// </summary>
        /// <param name="barberId">The barber id.</param>
        /// <param name="treatmentId">The treatment id.</param>
        /// <response code="204">The treatment was removed from the barber.</response>
        /// <response code="404">If the barber does not exist, or the treatment is not assigned to the barber.</response>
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
