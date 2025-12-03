namespace SalesInvoice.Application.DTOs.SalesOrders
{

    public class ReadSalesOrderDto
    {
        // Mapearemos tu 'SalesOrderId' aquí para que el frontend lo muestre como Número
        public string NumeroFactura { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Tax { get; set; }
        public decimal Total { get; set; }

        public string CustomerName { get; set; } = string.Empty;
        public string CustomerCedula { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty; // Útil para el envío de correos

        public List<ReadSalesOrderDetailDto> Details { get; set; } = new();
    }

    public class ReadSalesOrderDetailDto
    {
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Total => Quantity * UnitPrice;
    }
}
