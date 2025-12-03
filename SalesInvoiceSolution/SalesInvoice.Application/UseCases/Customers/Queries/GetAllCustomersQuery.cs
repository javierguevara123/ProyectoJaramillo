using MediatR;
using SalesInvoice.Application.Common;
using SalesInvoice.Domain.Entities;

namespace SalesInvoice.Application.UseCases.Customers.Queries
{
    public class GetAllCustomersQuery : IRequest<PagedResponse<Customer>>
    {
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public string? SearchTerm { get; set; }
    }
}
