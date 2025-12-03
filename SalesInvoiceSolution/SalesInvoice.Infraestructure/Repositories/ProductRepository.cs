using Microsoft.EntityFrameworkCore;
using SalesInvoice.Application.Exceptions;
using SalesInvoice.Domain.Entities;
using SalesInvoice.Domain.Interfaces.Repositories;
using SalesInvoice.Infrastructure.DataContexts;

namespace SalesInvoice.Infrastructure.Repositories
{
    public class ProductRepository : IProductRepository
    {
        private readonly SalesInvoiceDbContext _context;

        public ProductRepository(SalesInvoiceDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Product>> GetAllWithStockAsync()
        {
            return await _context.Products
                .Where(p => p.Stock > 0)
                .ToListAsync();
        }

        public async Task<bool> ExistsByCodeOrNameAsync(string code, string name, int? excludingProductId = null, CancellationToken cancellationToken = default)
        {
            var query = _context.Products.AsQueryable();

            if (excludingProductId.HasValue)
                query = query.Where(p => p.ProductId != excludingProductId.Value);

            return await query.AnyAsync(p => p.Code == code || p.Name == name, cancellationToken);
        }

        public async Task<Product?> GetByIdAsync(int productId)
        {
            return await _context.Products.FindAsync(productId);
        }

        public async Task<IEnumerable<Product>> GetAllAsync()
        {
            return await _context.Products.ToListAsync();
        }

        public async Task<int> AddAsync(Product product, CancellationToken cancellationToken)
        {
            await _context.Products.AddAsync(product, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            return product.ProductId;
        }

        public async Task<bool> UpdateAsync(Product product, byte[] originalRowVersion)
        {
            _context.Entry(product).Property(p => p.RowVersion).OriginalValue = originalRowVersion;
            _context.Products.Update(product);

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task DeleteAsync(int productId)
        {
            var product = await _context.Products.FindAsync(productId);
            if (product != null)
            {
                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<(IEnumerable<Product> Items, int TotalCount)> GetPagedAsync(int pageNumber, int pageSize, string? searchTerm)
        {
            var query = _context.Products.AsQueryable();

            // 1. Filtrado
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = searchTerm.ToLower();
                query = query.Where(p =>
                    p.Code.ToLower().Contains(searchTerm) ||
                    p.Name.ToLower().Contains(searchTerm)
                );
            }

            // 2. Conteo Total (antes de paginar)
            var totalCount = await query.CountAsync();

            // 3. Paginación
            var items = await query
                .OrderBy(p => p.Name) // Ordenar por nombre alfabéticamente
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, totalCount);
        }

        // --- VALIDACIONES ESPECÍFICAS ---
        public async Task<bool> ExistsByCodeAsync(string code)
        {
            return await _context.Products.AnyAsync(p => p.Code == code);
        }

        public async Task<bool> ExistsByNameAsync(string name)
        {
            return await _context.Products.AnyAsync(p => p.Name == name);
        }

        public async Task<bool> ExistsByCodeExcludingIdAsync(string code, int excludeProductId)
        {
            return await _context.Products.AnyAsync(p => p.Code == code && p.ProductId != excludeProductId);
        }

        public async Task<bool> ExistsByNameExcludingIdAsync(string name, int excludeProductId)
        {
            return await _context.Products.AnyAsync(p => p.Name == name && p.ProductId != excludeProductId);
        }
    }
}
