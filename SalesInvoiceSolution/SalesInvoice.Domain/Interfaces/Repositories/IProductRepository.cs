using SalesInvoice.Domain.Entities;

namespace SalesInvoice.Domain.Interfaces.Repositories;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(int productId);
    Task<IEnumerable<Product>> GetAllAsync();
    Task<int> AddAsync(Product product, CancellationToken cancellationToken);
    Task<bool> UpdateAsync(Product product, byte[] rowVersion);
    Task DeleteAsync(int productId);
    Task<IEnumerable<Product>> GetAllWithStockAsync();
    Task<bool> ExistsByCodeOrNameAsync(string code, string name, int? excludingProductId = null, CancellationToken cancellationToken = default);
    Task<(IEnumerable<Product> Items, int TotalCount)> GetPagedAsync(int pageNumber, int pageSize, string? searchTerm);
    // --- NUEVOS MÉTODOS PARA VALIDACIÓN INDIVIDUAL ---
    Task<bool> ExistsByCodeAsync(string code);
    Task<bool> ExistsByNameAsync(string name);

    // Para Update (excluyendo el propio ID)
    Task<bool> ExistsByCodeExcludingIdAsync(string code, int excludeProductId);
    Task<bool> ExistsByNameExcludingIdAsync(string name, int excludeProductId);
}
