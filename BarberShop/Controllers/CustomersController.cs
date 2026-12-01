using BarberShop.Core;
using BarberShop.DTO;
using BarberShop.Enums;
using BarberShop.Services;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace BarberShop.Controllers
{
    [ApiController]
    [Route("api/v1/customers")]
    public class CustomersController : ControllerBase
    {
        private readonly ICustomerService _customerService;

        public CustomersController(ICustomerService customerService)
        {
            _customerService = customerService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(PaginatedResult<CustomerReadDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PaginatedResult<CustomerReadDTO>>> GetAllCustomers(
            [Range(1, 100000)][FromQuery] int pageNumber = 1,
            [Range(1, 100)][FromQuery] int pageSize = 20,
            [FromQuery] CustomerSortBy? sortBy = null,
            [FromQuery] bool descending = false)
        {
            var customers = await _customerService.GetAllAsync(pageNumber, pageSize, sortBy, descending);
            return Ok(customers);
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(CustomerReadDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CustomerReadDTO>> GetCustomerById(Guid id)
        {
            var customer = await _customerService.GetByIdAsync(id);
            return Ok(customer);
        }

        [HttpPost]
        [ProducesResponseType(typeof(CustomerReadDTO), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<CustomerReadDTO>> CreateCustomer(CustomerUpsertDTO dto)
        {
            var customer = await _customerService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetCustomerById), new { id = customer.Id }, customer);
        }

        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(CustomerReadDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<CustomerReadDTO>> UpdateCustomer(Guid id, CustomerUpsertDTO dto)
        {
            var customer = await _customerService.UpdateAsync(id, dto);
            return Ok(customer);
        }

        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult> DeleteCustomer(Guid id)
        {
            await _customerService.DeleteAsync(id);
            return NoContent();
        }
    }
}
