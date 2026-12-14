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

        /// <summary>
        /// Gets a paginated list of customers that are not deleted.
        /// </summary>
        /// <param name="pageNumber">The page number (1-based, 1–100000). Default is 1.</param>
        /// <param name="pageSize">The number of customers per page (1–100). Default is 20.</param>
        /// <param name="sortBy">Optional sort field: Lastname, Firstname or Email. Default is Lastname.</param>
        /// <param name="descending">Sorts in descending order. Default is false.</param>
        /// <returns>A page of customers with pagination info.</returns>
        /// <response code="200">Returns the requested page (an empty page if it is past the end).</response>
        /// <response code="400">If a query parameter is invalid (e.g. an unknown sortBy value or a page size above 100).</response>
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

        /// <summary>
        /// Gets a customer by its id.
        /// </summary>
        /// <param name="id">The customer id.</param>
        /// <returns>The customer.</returns>
        /// <response code="200">Returns the customer.</response>
        /// <response code="404">If the customer does not exist or has been deleted.</response>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(CustomerReadDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CustomerReadDTO>> GetCustomerById(Guid id)
        {
            var customer = await _customerService.GetByIdAsync(id);
            return Ok(customer);
        }

        /// <summary>
        /// Creates a customer.
        /// </summary>
        /// <param name="dto">The customer's first name, last name, email and phone number (10 digits).</param>
        /// <returns>The created customer.</returns>
        /// <response code="201">Returns the created customer and its location.</response>
        /// <response code="400">If the data is invalid.</response>
        /// <response code="409">If another customer already uses the email.</response>
        [HttpPost]
        [ProducesResponseType(typeof(CustomerReadDTO), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<CustomerReadDTO>> CreateCustomer(CustomerUpsertDTO dto)
        {
            var customer = await _customerService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetCustomerById), new { id = customer.Id }, customer);
        }

        /// <summary>
        /// Replaces all fields of a customer.
        /// </summary>
        /// <param name="id">The customer id.</param>
        /// <param name="dto">The new first name, last name, email and phone number.</param>
        /// <returns>The updated customer.</returns>
        /// <response code="200">Returns the updated customer.</response>
        /// <response code="400">If the data is invalid.</response>
        /// <response code="404">If the customer does not exist or has been deleted.</response>
        /// <response code="409">If another customer already uses the email.</response>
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

        /// <summary>
        /// Deletes a customer (soft delete). The email becomes free for a new customer.
        /// </summary>
        /// <param name="id">The customer id.</param>
        /// <response code="204">The customer was deleted.</response>
        /// <response code="404">If the customer does not exist or has already been deleted.</response>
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
