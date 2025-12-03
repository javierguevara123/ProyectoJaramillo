using MediatR;
using SalesInvoice.Application.Common;
using SalesInvoice.Application.DTOs.SalesOrders;

namespace SalesInvoice.Application.UseCases.SalesOrders.Queries
{
    public class GetAllSalesOrdersQuery : IRequest<PagedResponse<ReadSalesOrderDto>>
    {
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public string? SearchTerm { get; set; }
    }
}
