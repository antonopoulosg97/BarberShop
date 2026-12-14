using BarberShop.DTO;
using BarberShop.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace BarberShop.Controllers
{
    [ApiController]
    [Route("api/v1/appointments")]

    public class AppointmentsController : ControllerBase
    {
        private readonly IAppointmentService _appointmentService;

        public AppointmentsController(IAppointmentService appointmentService)
        {
            _appointmentService = appointmentService;
        }

        /// <summary>
        /// Gets all of the shop's appointments for a date (every status), sorted by start time.
        /// </summary>
        /// <param name="date">The date (yyyy-MM-dd).</param>
        /// <returns>The appointments of that day.</returns>
        /// <response code="200">Returns the appointments (an empty list if there are none).</response>
        /// <response code="400">If the date is missing or invalid.</response>
        [HttpGet]
        [ProducesResponseType(typeof(List<AppointmentReadDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<List<AppointmentReadDTO>>> GetByDate([FromQuery, BindRequired] DateOnly date)
        {
            var appointments = await _appointmentService.GetByDateAsync(date);
            return Ok(appointments);
        }

        /// <summary>
        /// Gets an appointment by its id (any status, including cancelled).
        /// </summary>
        /// <param name="id">The appointment id.</param>
        /// <returns>The appointment.</returns>
        /// <response code="200">Returns the appointment.</response>
        /// <response code="404">If the appointment does not exist.</response>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(AppointmentReadDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<AppointmentReadDTO>> GetAppointmentById(Guid id)
        {
            var appointment = await _appointmentService.GetByIdAsync(id);
            return Ok(appointment);
        }

        /// <summary>
        /// Gets a barber's appointments for a date (every status), sorted by start time.
        /// </summary>
        /// <param name="barberId">The barber id.</param>
        /// <param name="date">The date (yyyy-MM-dd).</param>
        /// <returns>The barber's appointments of that day.</returns>
        /// <response code="200">Returns the appointments (an empty list if there are none).</response>
        /// <response code="400">If the date is missing or invalid.</response>
        /// <response code="404">If the barber does not exist or has been deleted.</response>
        [HttpGet("/api/v1/barbers/{barberId:guid}/appointments")]
        [ProducesResponseType(typeof(List<AppointmentReadDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<AppointmentReadDTO>>> GetByBarberAndDate(Guid barberId, [FromQuery, BindRequired] DateOnly date)
        {
            var appointments = await _appointmentService.GetByBarberAndDateAsync(barberId, date);
            return Ok(appointments);
        }

        /// <summary>
        /// Books an appointment and sends a confirmation email to the customer.
        /// </summary>
        /// <param name="dto">The barber, customer, treatment and start time (one of the times returned by available-slots).</param>
        /// <returns>The booked appointment.</returns>
        /// <response code="201">Returns the booked appointment and its location.</response>
        /// <response code="400">If the data is invalid, the date is outside the booking window, or the barber does not offer the treatment.</response>
        /// <response code="404">If the barber, customer or treatment does not exist or has been deleted.</response>
        /// <response code="409">If the time is not available, or the customer already has an overlapping appointment.</response>
        [HttpPost]
        [ProducesResponseType(typeof(AppointmentReadDTO), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<AppointmentReadDTO>> CreateAppointment(AppointmentCreateDTO dto)
        {
            var appointment = await _appointmentService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetAppointmentById), new { id = appointment.Id }, appointment);
        }

        /// <summary>
        /// Cancels a booked appointment that has not started yet, frees its time and sends a cancellation email.
        /// </summary>
        /// <param name="id">The appointment id.</param>
        /// <returns>The cancelled appointment.</returns>
        /// <response code="200">Returns the cancelled appointment.</response>
        /// <response code="404">If the appointment does not exist.</response>
        /// <response code="409">If the appointment is not booked (already cancelled or completed) or has already started.</response>
        [HttpPost("{id:guid}/cancel")]
        [ProducesResponseType(typeof(AppointmentReadDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<AppointmentReadDTO>> CancelAppointment(Guid id)
        {
            var appointment = await _appointmentService.CancelAsync(id);
            return Ok(appointment);
        }

        /// <summary>
        /// Marks a booked appointment that has already started as completed.
        /// </summary>
        /// <param name="id">The appointment id.</param>
        /// <returns>The completed appointment.</returns>
        /// <response code="200">Returns the completed appointment.</response>
        /// <response code="404">If the appointment does not exist.</response>
        /// <response code="409">If the appointment is not booked or has not started yet.</response>
        [HttpPost("{id:guid}/complete")]
        [ProducesResponseType(typeof(AppointmentReadDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<AppointmentReadDTO>> CompleteAppointment(Guid id)
        {
            var appointment = await _appointmentService.CompleteAsync(id);
            return Ok(appointment);
        }
    }
}
