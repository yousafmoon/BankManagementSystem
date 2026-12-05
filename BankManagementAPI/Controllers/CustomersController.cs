
using BankManagementAPI.DTOs;
using BankManagementAPI.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankManagementAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class CustomersController : ControllerBase
    {
        private readonly ICustomerService _customerService;

        public CustomersController(ICustomerService customerService)
        {
            _customerService = customerService;
        }

        // ADMIN ONLY: CREATE CUSTOMER
        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<ActionResult<CustomerResponseDto>> CreateCustomer(
            CustomerCreateDto dto)
        {
            var result = await _customerService.CreateCustomerAsync(dto);

            return CreatedAtAction(
                nameof(GetCustomerById),
                new { id = result.Id },
                result);
        }

        // ADMIN ONLY: GET ALL CUSTOMERS
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<ActionResult<List<CustomerResponseDto>>> GetAllCustomers()
        {
            var customers = await _customerService.GetAllCustomersAsync();

            return Ok(customers);
        }

        // ADMIN ONLY: GET CUSTOMER BY ID
        [Authorize(Roles = "Admin")]
        [HttpGet("{id}")]
        public async Task<ActionResult<CustomerResponseDto>> GetCustomerById(
            int id)
        {
            var customer = await _customerService.GetCustomerByIdAsync(id);

            if (customer == null)
            {
                return NotFound();
            }

            return Ok(customer);
        }

        // ADMIN ONLY: UPDATE CUSTOMER
        [Authorize(Roles = "Admin")]
        [HttpPut("{id}")]
        public async Task<ActionResult<CustomerResponseDto>> UpdateCustomer(
            int id,
            CustomerUpdateDto dto)
        {
            var updatedCustomer =
                await _customerService.UpdateCustomerAsync(id, dto);

            if (updatedCustomer == null)
            {
                return NotFound();
            }

            return Ok(updatedCustomer);
        }

        // ADMIN ONLY: DELETE CUSTOMER
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteCustomer(int id)
        {
            var isDeleted =
                await _customerService.DeleteCustomerAsync(id);

            if (!isDeleted)
            {
                return NotFound();
            }

            return NoContent();
        }

        // CUSTOMER ONLY: GET OWN PROFILE
        [Authorize(Roles = "Customer")]
        [HttpGet("me")]
        public async Task<ActionResult<CustomerResponseDto>> GetMyProfile()
        {
            var customerIdClaim = User.FindFirst("CustomerId")?.Value;

            if (!int.TryParse(customerIdClaim, out int customerId))
            {
                return Forbid();
            }

            var customer =
                await _customerService.GetCustomerByIdAsync(customerId);

            if (customer == null)
            {
                return NotFound();
            }

            return Ok(customer);
        }
    }
}
