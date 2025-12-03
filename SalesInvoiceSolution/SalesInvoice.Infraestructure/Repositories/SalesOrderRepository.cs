using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SalesInvoice.Domain.Entities;
using SalesInvoice.Domain.Interfaces.Repositories;
using SalesInvoice.Infrastructure.DataContexts;
using System.Data;

namespace SalesInvoice.Infrastructure.Repositories;

public class SalesOrderRepository : ISalesOrderRepository
{
    private readonly SalesInvoiceDbContext _context;

    public SalesOrderRepository(SalesInvoiceDbContext context)
    {
        _context = context;
    }

    public async Task<string> AddAsync(SalesOrder salesOrder, CancellationToken cancellationToken)
    {
        await _context.SalesOrders.AddAsync(salesOrder, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return salesOrder.SalesOrderId;
    }

    public async Task<SalesOrder?> GetByIdAsync(string salesOrderId)
    {
        return await _context.SalesOrders
            .Include(o => o.OrderDetails)
                .ThenInclude(d => d.Product) // Incluye el producto de cada detalle
            .Include(o => o.Customer)
            .FirstOrDefaultAsync(o => o.SalesOrderId == salesOrderId);
    }


    public async Task<IEnumerable<SalesOrder>> GetAllAsync()
    {
        return await _context.SalesOrders
            .Include(o => o.OrderDetails)
                .ThenInclude(d => d.Product) // Incluye el producto asociado a cada detalle
            .Include(o => o.Customer)
            .ToListAsync();
    }

    // === MÉTODO CORREGIDO: Solo envía los parámetros que el SP espera ===
    public async Task<string> CreateOrderViaSpAsync(int customerId, string jsonDetails, string notes)
    {
        var orderNumber = string.Empty;
        var errorMessage = string.Empty;

        var connection = _context.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open) await connection.OpenAsync();

        using (var command = connection.CreateCommand())
        {
            command.CommandText = "sp_CreateSalesOrder";
            command.CommandType = CommandType.StoredProcedure;

            // 1. Parámetros de Entrada (SOLO LOS QUE EXISTEN EN EL SP)
            var pCust = new SqlParameter("@CustomerId", customerId);
            var pJson = new SqlParameter("@JsonDetails", jsonDetails);
            // ELIMINADOS: @Notes y @CreatedBy porque tu tabla y SP no los tienen

            // 2. Parámetros de Salida
            var pOrderId = new SqlParameter("@GeneratedOrderId", SqlDbType.NVarChar, 450) { Direction = ParameterDirection.Output };
            var pError = new SqlParameter("@ErrorMessage", SqlDbType.NVarChar, 500) { Direction = ParameterDirection.Output };

            // 3. Agregar SOLO estos 4 parámetros
            command.Parameters.AddRange(new[] { pCust, pJson, pOrderId, pError });

            // Ejecutar
            await command.ExecuteNonQueryAsync();

            // Leer Outputs
            if (pError.Value != DBNull.Value)
                errorMessage = pError.Value.ToString();

            if (pOrderId.Value != DBNull.Value)
                orderNumber = pOrderId.Value.ToString();
        }

        if (!string.IsNullOrEmpty(errorMessage))
        {
            throw new Exception(errorMessage);
        }

        return orderNumber;
    }

    public Task<IEnumerable<SalesOrder>> GetSalesOrdersByCustomerIdAsync(string customerId)
    {
        throw new NotImplementedException();
    }
    public async Task<DateTime> GetDateServerAsync()
    {
        using var connection = _context.Database.GetDbConnection();
        using var command = connection.CreateCommand();

        command.CommandText = "SELECT GETDATE()";
        command.CommandType = CommandType.Text;

        if (connection.State != ConnectionState.Open)
            await connection.OpenAsync();

        var result = await command.ExecuteScalarAsync();
        return Convert.ToDateTime(result);
    }


    public async Task UpdateAsync(SalesOrder salesOrder)
    {
        _context.SalesOrders.Update(salesOrder);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(string salesOrderId)
    {
        var order = await _context.SalesOrders
            .Include(o => o.OrderDetails)
            .FirstOrDefaultAsync(o => o.SalesOrderId == salesOrderId);

        if (order != null)
        {
            _context.SalesOrderDetails.RemoveRange(order.OrderDetails);
            _context.SalesOrders.Remove(order);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<int?> GetSalesOrderCountAsync()
    {
        return await _context.SalesOrders.CountAsync();
    }

    public async Task<(IEnumerable<SalesOrder> Items, int TotalCount)> GetPagedAsync(int pageNumber, int pageSize, string? searchTerm)
    {
        var query = _context.SalesOrders
            .Include(o => o.Customer) // Incluimos cliente para poder buscar por nombre
            .AsQueryable();

        // 1. Filtrado (Buscamos por ID Factura o Nombre de Cliente)
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            searchTerm = searchTerm.ToLower();
            query = query.Where(x =>
                x.SalesOrderId.ToLower().Contains(searchTerm) ||
                (x.Customer != null && (x.Customer.FirstName + " " + x.Customer.LastName).ToLower().Contains(searchTerm))
            );
        }

        // 2. Conteo Total
        var totalCount = await query.CountAsync();

        // 3. Paginación (Ordenamos por fecha descendente para ver las últimas primero)
        var items = await query
            .OrderByDescending(x => x.Date)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

}
