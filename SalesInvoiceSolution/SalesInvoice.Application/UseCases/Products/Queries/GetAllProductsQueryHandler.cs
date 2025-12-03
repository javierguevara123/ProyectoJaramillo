using MediatR;
using SalesInvoice.Application.Common;
using SalesInvoice.Domain.Entities;
using SalesInvoice.Domain.Interfaces.Repositories;

namespace SalesInvoice.Application.UseCases.Products.Queries
{
    public class GetAllProductsQueryHandler : IRequestHandler<GetAllProductsQuery, PagedResponse<Product>>
    {
        private readonly IProductRepository _productRepository;

        public GetAllProductsQueryHandler(IProductRepository productRepository)
        {
            _productRepository = productRepository;
        }

        public async Task<PagedResponse<Product>> Handle(GetAllProductsQuery request, CancellationToken cancellationToken)
        {
            var result = await _productRepository.GetPagedAsync(request.PageNumber, request.PageSize, request.SearchTerm);

            return new PagedResponse<Product>(
                result.Items,
                request.PageNumber,
                request.PageSize,
                result.TotalCount
            );
        }
    }
}
