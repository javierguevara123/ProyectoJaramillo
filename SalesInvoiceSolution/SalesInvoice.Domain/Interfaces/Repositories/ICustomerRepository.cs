using SalesInvoice.Domain.Entities;

namespace SalesInvoice.Domain.Interfaces.Repositories;

public interface ICustomerRepository
{
    Task<bool> ExistsByCedulaOrEmailExcludingIdAsync(string cedula, string email, int excludeCustomerId, CancellationToken cancellationToken);
    Task<bool> ExistsByCedulaOrEmailAsync(string cedula, string email, CancellationToken cancellationToken);
    Task<Customer?> GetByIdAsync(int customerId);
    Task<(IEnumerable<Customer> Items, int TotalCount)> GetPagedAsync(int pageNumber, int pageSize, string? searchTerm);
    Task<int> AddAsync(Customer customer, CancellationToken cancellationToken);
    Task<bool> UpdateAsync(Customer customer, byte[] rowVersion);
    Task DeleteAsync(int customerId);
    Task<bool> ExistsByCedulaAsync(string cedula);
    Task<bool> ExistsByEmailAsync(string email);
    // Para Update: valida si existe en OTRO registro
    Task<bool> ExistsByCedulaExcludingIdAsync(string cedula, int excludeCustomerId, CancellationToken cancellationToken);
    Task<bool> ExistsByEmailExcludingIdAsync(string email, int excludeCustomerId, CancellationToken cancellationToken);
}
