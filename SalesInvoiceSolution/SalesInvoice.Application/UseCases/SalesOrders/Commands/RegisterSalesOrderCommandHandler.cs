using MediatR;
using SalesInvoice.Application.DTOs.SalesOrders;
using SalesInvoice.Domain.Interfaces.Repositories;
using System.Text.Json;

namespace SalesInvoice.Application.UseCases.SalesOrders.Commands;

public class RegisterSalesOrderCommandHandler : IRequestHandler<RegisterSalesOrderCommand, string>
{
    private readonly ISalesOrderRepository _repository;

    public RegisterSalesOrderCommandHandler(ISalesOrderRepository repository)
    {
        _repository = repository;
    }

    public async Task<string> Handle(RegisterSalesOrderCommand request, CancellationToken cancellationToken)
    {
        var dto = request.SalesOrderDto;

        // 1. Convertir los detalles a JSON tal como lo espera el SP
        // Formato esperado: [{"product_id":1,"quantity":2,"unit_price":10.50}]
        var detailsList = dto.OrderDetails.Select(d => new
        {
            product_id = d.ProductId,
            quantity = d.Quantity,
            unit_price = d.UnitPrice
        }).ToList();

        string jsonDetails = JsonSerializer.Serialize(detailsList);

        // 2. Llamar al Repositorio para ejecutar el SP
        // Pasamos el ID del cliente y el JSON
        string orderNumber = await _repository.CreateOrderViaSpAsync(dto.CustomerId, jsonDetails, "Venta Web");

        return orderNumber; // Retorna ej: "ORD-000005"
    }
}