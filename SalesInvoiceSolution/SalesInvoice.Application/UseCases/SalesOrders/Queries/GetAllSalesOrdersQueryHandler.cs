using MediatR;
using SalesInvoice.Application.Common;
using SalesInvoice.Application.DTOs.SalesOrders;
using SalesInvoice.Domain.Interfaces.Repositories;

namespace SalesInvoice.Application.UseCases.SalesOrders.Queries
{
    // CAMBIO 1: Implementa IRequestHandler devolviendo PagedResponse<ReadSalesOrderDto>
    public class GetAllSalesOrdersQueryHandler : IRequestHandler<GetAllSalesOrdersQuery, PagedResponse<ReadSalesOrderDto>>
    {
        private readonly ISalesOrderRepository _repository;

        public GetAllSalesOrdersQueryHandler(ISalesOrderRepository repository)
        {
            _repository = repository;
        }

        public async Task<PagedResponse<ReadSalesOrderDto>> Handle(GetAllSalesOrdersQuery request, CancellationToken cancellationToken)
        {
            // CAMBIO 2: Usar GetPagedAsync en lugar de GetAllAsync
            // Pasamos número de página, tamaño y término de búsqueda
            var result = await _repository.GetPagedAsync(request.PageNumber, request.PageSize, request.SearchTerm);

            // CAMBIO 3: Mapear a ReadSalesOrderDto (DTO Seguro)
            var dtos = result.Items.Select(order => new ReadSalesOrderDto
            {
                NumeroFactura = order.SalesOrderId,
                Date = order.Date,
                Subtotal = order.Subtotal,
                Tax = order.Tax,
                Total = order.Total,

                // Validaciones de nulos para evitar errores
                CustomerName = order.Customer != null ? $"{order.Customer.FirstName} {order.Customer.LastName}" : "Sin Cliente",
                CustomerCedula = order.Customer?.Cedula ?? "",

                // En el listado general solemos dejar los detalles vacíos para que cargue rápido,
                // pero si los necesitas, puedes mapearlos aquí también.
                Details = new List<ReadSalesOrderDetailDto>()
            }).ToList();

            // CAMBIO 4: Devolver el objeto PagedResponse con la metadata
            return new PagedResponse<ReadSalesOrderDto>(
                dtos,
                request.PageNumber,
                request.PageSize,
                result.TotalCount
            );
        }
    }
}