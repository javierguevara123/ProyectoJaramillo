using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesInvoice.Application.DTOs;
using SalesInvoice.Application.DTOs.Customers;
using SalesInvoice.Application.Exceptions;
using SalesInvoice.Application.UseCases.Customers.Commands;
using SalesInvoice.Application.UseCases.Customers.Queries;
using SalesInvoice.Infrastructure.Exceptions;

namespace SalesInvoice.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class CustomerController : ControllerBase
{
    private readonly IMediator _mediator;

    public CustomerController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // Solo Admin puede crear clientes
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Register([FromBody] CreateCustomerDto dto)
    {
        var command = new RegisterCustomerCommand(dto);
        try
        {
            var newCustomerId = await _mediator.Send(command);
            return CreatedAtAction(nameof(GetById), new { id = newCustomerId }, newCustomerId);
        }
        catch (DuplicateCustomerException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }


    // Tanto Admin como Usuario pueden obtener un cliente por id
    [HttpGet("{id}")]
    [Authorize(Roles = "Admin,Usuario")]
    public async Task<IActionResult> GetById(int id)
    {
        var customer = await _mediator.Send(new GetCustomerByIdQuery(id));
        return customer != null ? Ok(customer) : NotFound();
    }

    // Tanto Admin como Usuario pueden obtener todos los clientes
    [HttpGet]
    [Authorize(Roles = "Admin,Usuario")]
    public async Task<IActionResult> GetAll([FromQuery] PaginationFilter filter)
    {
        // Mapear el filtro del controlador al Query de MediatR
        var query = new GetAllCustomersQuery
        {
            PageNumber = filter.PageNumber,
            PageSize = filter.PageSize,
            SearchTerm = filter.SearchTerm
        };

        var response = await _mediator.Send(query);
        return Ok(response);
    }

    // Solo Admin puede actualizar clientes
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCustomerDto dto)
    {
        dto.CustomerId = id;

        try
        {
            var result = await _mediator.Send(new UpdateCustomerCommand(dto));
            if (!result)
                return NotFound(new { success = false, message = "Cliente no encontrado." });

            return Ok(new { success = true, message = "Cliente actualizado correctamente." });
        }
        catch (ConcurrencyException ex)
        {
            return Conflict(new { success = false, message = ex.Message });
        }
        catch (DuplicateCustomerException ex)
        {
            return Conflict(new { success = false, message = ex.Message });
        }
    }


    // Solo Admin puede eliminar clientes
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _mediator.Send(new DeleteCustomerCommand(id));
        return deleted ? NoContent() : NotFound();
    }
}
