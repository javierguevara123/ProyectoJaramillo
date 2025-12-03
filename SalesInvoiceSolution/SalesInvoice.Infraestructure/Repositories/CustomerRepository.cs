using Microsoft.EntityFrameworkCore;
using SalesInvoice.Application.Exceptions;
using SalesInvoice.Domain.Entities;
using SalesInvoice.Domain.Interfaces.Repositories;
using SalesInvoice.Infrastructure.DataContexts;
using System.Data;

namespace SalesInvoice.Infrastructure.Repositories
{
    public class CustomerRepository : ICustomerRepository
    {
        private readonly SalesInvoiceDbContext _context;

        public CustomerRepository(SalesInvoiceDbContext context)
        {
            _context = context;
        }

        public async Task<bool> ExistsByCedulaOrEmailAsync(string cedula, string email, CancellationToken cancellationToken)
        {
            return await _context.Customers.AnyAsync(c =>
                c.Cedula == cedula || c.Email == email, cancellationToken);
        }

        public async Task<bool> ExistsByCedulaOrEmailExcludingIdAsync(string cedula, string email, int excludeCustomerId, CancellationToken cancellationToken)
        {
            return await _context.Customers.AnyAsync(c =>
                (c.Cedula == cedula || c.Email == email) && c.CustomerId != excludeCustomerId, cancellationToken);
        }

        public async Task<Customer?> GetByIdAsync(int customerId)
        {
            return await _context.Customers.FindAsync(customerId);
        }

        public async Task<(IEnumerable<Customer> Items, int TotalCount)> GetPagedAsync(int pageNumber, int pageSize, string? searchTerm)
        {
            // 1. Empezamos con la consulta base (IQueryable, aún no se ejecuta en BD)
            var query = _context.Customers.AsQueryable();

            // 2. Aplicar Filtro de Búsqueda (SI EXISTE)
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = searchTerm.ToLower();
                query = query.Where(x =>
                    x.Cedula.Contains(searchTerm) ||
                    x.FirstName.ToLower().Contains(searchTerm) ||
                    x.LastName.ToLower().Contains(searchTerm) ||
                    x.Email.ToLower().Contains(searchTerm)
                );
            }

            // 3. Contar el total de registros que cumplen el filtro (NECESARIO para el frontend)
            var totalCount = await query.CountAsync();

            // 4. Aplicar Paginación (Skip y Take) y ordenar (OrderBy es obligatorio para Skip)
            var items = await query
                .OrderBy(x => x.LastName) // O ordena por Id o FechaCreacion
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, totalCount);
        }

        public async Task<int> AddAsync(Customer customer, CancellationToken cancellationToken)
        {
            await _context.Customers.AddAsync(customer, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            return customer.CustomerId;
        }

        public async Task<bool> UpdateAsync(Customer customer, byte[] originalRowVersion)
        {
            _context.Entry(customer).Property(c => c.RowVersion).OriginalValue = originalRowVersion;
            _context.Customers.Update(customer);

            try
            {
                await _context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ConcurrencyException("El registro fue modificado por otro usuario. Por favor, actualice la página.");
            }
        }

        public async Task<bool> ExistsByCedulaAsync(string cedula)
        {
            return await _context.Customers.AnyAsync(c => c.Cedula == cedula);
        }

        public async Task<bool> ExistsByEmailAsync(string email)
        {
            return await _context.Customers.AnyAsync(c => c.Email == email);
        }

        public async Task<bool> ExistsByCedulaExcludingIdAsync(string cedula, int excludeCustomerId, CancellationToken cancellationToken)
        {
            return await _context.Customers.AnyAsync(c => c.Cedula == cedula && c.CustomerId != excludeCustomerId, cancellationToken);
        }

        public async Task<bool> ExistsByEmailExcludingIdAsync(string email, int excludeCustomerId, CancellationToken cancellationToken)
        {
            return await _context.Customers.AnyAsync(c => c.Email == email && c.CustomerId != excludeCustomerId, cancellationToken);
        }

        public async Task DeleteAsync(int customerId)
        {
            var customer = await _context.Customers.FindAsync(customerId);
            if (customer != null)
            {
                _context.Customers.Remove(customer);
                await _context.SaveChangesAsync();
            }
        }
    }
}
