using MediatR;
using SalesInvoice.Application.Common;
using SalesInvoice.Domain.Entities;
using SalesInvoice.Domain.Interfaces.Repositories;

namespace SalesInvoice.Application.UseCases.Customers.Queries
{
    public class GetAllCustomersQueryHandler : IRequestHandler<GetAllCustomersQuery, PagedResponse<Customer>>
    {
        private readonly ICustomerRepository _customerRepository;

        public GetAllCustomersQueryHandler(ICustomerRepository customerRepository)
        {
            _customerRepository = customerRepository;
        }

        public async Task<PagedResponse<Customer>> Handle(GetAllCustomersQuery request, CancellationToken cancellationToken)
        {
            // Llamar al repositorio pasando los parámetros
            var result = await _customerRepository.GetPagedAsync(request.PageNumber, request.PageSize, request.SearchTerm);

            // Envolver en la respuesta estandarizada
            return new PagedResponse<Customer>(
                result.Items,
                request.PageNumber,
                request.PageSize,
                result.TotalCount
            );
        }
    }
}
