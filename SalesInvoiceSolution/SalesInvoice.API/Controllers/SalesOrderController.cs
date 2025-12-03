using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesInvoice.Application.DTOs;
using SalesInvoice.Application.DTOs.SalesOrders;
using SalesInvoice.Application.UseCases.SalesOrders.Commands;
using SalesInvoice.Application.UseCases.SalesOrders.Queries;
using SalesInvoice.Domain.Entities;
using System.Net;
using System.Net.Mail;

namespace SalesInvoice.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SalesOrderController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SalesOrderController(IMediator mediator)
        {
            _mediator = mediator;
        }

        // --- CREAR CON STORED PROCEDURE ---
        [HttpPost]
        [Authorize(Roles = "Admin,Usuario")]
        public async Task<IActionResult> CreateSalesOrder([FromBody] CreateSalesOrderDto dto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var command = new RegisterSalesOrderCommand(dto);
                var orderNumber = await _mediator.Send(command, cancellationToken);

                return CreatedAtAction(nameof(GetById), new { id = orderNumber }, new { OrderNumber = orderNumber, Message = "Factura creada exitosamente" });
            }
            catch (Exception ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }

        // --- ENVIAR CORREO ---
        [HttpPost("EnviarCorreo")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> EnviarCorreo([FromForm] EnviarFacturaEmailDto dto)
        {
            if (dto.Pdf == null || string.IsNullOrEmpty(dto.Email))
                return BadRequest("Faltan datos (PDF o Email)");

            try
            {
                using var ms = new MemoryStream();
                await dto.Pdf.CopyToAsync(ms);
                ms.Position = 0;

                var smtp = new SmtpClient("smtp.gmail.com")
                {
                    Port = 587,
                    Credentials = new NetworkCredential("jefferguevara2003@gmail.com", "eoit lnzi odiz rxqz"),
                    EnableSsl = true
                };

                var message = new MailMessage
                {
                    From = new MailAddress("jefferguevara2003@gmail.com"),
                    Subject = "Factura electrónica",
                    Body = "Adjunto encontrará su factura en PDF.",
                    IsBodyHtml = false
                };

                message.To.Add(dto.Email);
                message.Attachments.Add(new Attachment(ms, dto.Pdf.FileName, "application/pdf"));

                await smtp.SendMailAsync(message);
                return Ok(new { message = "Correo enviado" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Error al enviar correo: {ex.Message}" });
            }
        }

        // --- OBTENER POR ID ---
        [HttpGet("{id}")]
        [Authorize(Roles = "Admin,Usuario")]
        public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
        {
            var query = new GetSalesOrderByIdQuery(id);
            var salesOrderDto = await _mediator.Send(query, cancellationToken);

            if (salesOrderDto == null)
                return NotFound();

            // Si tu Handler ya devuelve el DTO, no necesitas mapear nada, solo devolverlo.
            // Si devuelve la Entidad, usa MapToDto(salesOrder).
            return Ok(salesOrderDto);
        }

        // --- OBTENER TODOS ---
        [HttpGet]
        [Authorize(Roles = "Admin,Usuario")]
        public async Task<IActionResult> GetAll([FromQuery] PaginationFilter filter)
        {
            var query = new GetAllSalesOrdersQuery
            {
                PageNumber = filter.PageNumber,
                PageSize = filter.PageSize,
                SearchTerm = filter.SearchTerm
            };

            var response = await _mediator.Send(query);
            return Ok(response);
        }

        [HttpGet("last")]
        public async Task<IActionResult> GetLastOrderNumber()
        {
            var lastNumber = await _mediator.Send(new GetLastSalesOrderNumberQuery());
            return Ok(new { numeroFactura = lastNumber ?? 0 });
        }

        [HttpGet("date")]
        public async Task<IActionResult> GetDateServerAsync()
        {
            var serverDate = await _mediator.Send(new GetDateServerQuery());
            return Ok(new { fechaFactura = serverDate });
        }

        // --- MÉTODO DE MAPEO MANUAL ---
        private ReadSalesOrderDto MapToDto(SalesOrder order)
        {
            return new ReadSalesOrderDto
            {
                NumeroFactura = order.SalesOrderId,
                Date = order.Date,
                Subtotal = order.Subtotal,
                Tax = order.Tax,
                Total = order.Total,
                CustomerName = order.Customer != null ? $"{order.Customer.FirstName} {order.Customer.LastName}" : "Sin Cliente",
                CustomerCedula = order.Customer?.Cedula ?? "",

                // CORRECCIÓN AQUÍ: Eliminamos la asignación manual de 'Total'
                Details = order.OrderDetails?.Select(d => new ReadSalesOrderDetailDto
                {
                    ProductName = d.Product?.Name ?? "Producto",
                    Quantity = d.Quantity,
                    UnitPrice = d.UnitPrice
                    // Total = ...  <-- ELIMINADO porque es propiedad calculada (read-only)
                }).ToList() ?? new List<ReadSalesOrderDetailDto>()
            };
        }
    }
}