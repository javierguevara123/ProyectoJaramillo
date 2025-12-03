using MediatR;
using SalesInvoice.Application.Common;
using SalesInvoice.Domain.Entities;

namespace SalesInvoice.Application.UseCases.Products.Queries
{
    public class GetAllProductsQuery : IRequest<PagedResponse<Product>>
    {
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public string? SearchTerm { get; set; }
    }
}
