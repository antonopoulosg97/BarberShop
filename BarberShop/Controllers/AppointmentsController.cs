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

        [HttpGet]
        [ProducesResponseType(typeof(List<AppointmentReadDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<List<AppointmentReadDTO>>> GetByDate([FromQuery, BindRequired] DateOnly date)
        {
            var appointments = await _appointmentService.GetByDateAsync(date);
            return Ok(appointments);
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(AppointmentReadDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<AppointmentReadDTO>> GetAppointmentById(Guid id)
        {
            var appointment = await _appointmentService.GetByIdAsync(id);
            return Ok(appointment);
        }

        [HttpGet("/api/v1/barbers/{barberId:guid}/appointments")]
        [ProducesResponseType(typeof(List<AppointmentReadDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<AppointmentReadDTO>>> GetByBarberAndDate(Guid barberId, [FromQuery, BindRequired] DateOnly date)
        {
            var appointments = await _appointmentService.GetByBarberAndDateAsync(barberId, date);
            return Ok(appointments);
        }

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

        [HttpPost("{id:guid}/cancel")]
        [ProducesResponseType(typeof(AppointmentReadDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<AppointmentReadDTO>> CancelAppointment(Guid id)
        {
            var appointment = await _appointmentService.CancelAsync(id);
            return Ok(appointment);
        }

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
