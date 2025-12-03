using MediatR;
using SalesInvoice.Domain.Interfaces.Repositories;

namespace SalesInvoice.Application.UseCases.SalesOrders.Queries
{
    public class GetLastSalesOrderNumberQuery : IRequest<int?> { }

    public class GetLastSalesOrderNumberHandler : IRequestHandler<GetLastSalesOrderNumberQuery, int?>
    {
        private readonly ISalesOrderRepository _repository;

        public GetLastSalesOrderNumberHandler(ISalesOrderRepository repository)
        {
            _repository = repository;
        }

        public async Task<int?> Handle(GetLastSalesOrderNumberQuery request, CancellationToken cancellationToken)
        {
            return await _repository.GetSalesOrderCountAsync();
        }
    }


}