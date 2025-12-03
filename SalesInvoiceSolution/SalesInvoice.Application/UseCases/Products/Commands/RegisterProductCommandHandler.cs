using MediatR;
using SalesInvoice.Domain.Entities;
using SalesInvoice.Domain.Interfaces.Repositories;
using SalesInvoice.Infrastructure.Exceptions;

namespace SalesInvoice.Application.UseCases.Products.Commands;

public class RegisterProductCommandHandler : IRequestHandler<RegisterProductCommand, int>
{
    private readonly IProductRepository _productRepository;

    public RegisterProductCommandHandler(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<int> Handle(RegisterProductCommand request, CancellationToken cancellationToken)
    {
        var dto = request.ProductDto;

        // 1. Validar CÓDIGO
        if (await _productRepository.ExistsByCodeAsync(dto.Code))
        {
            throw new DuplicateProductException("El código del producto ya existe.");
        }

        // 2. Validar NOMBRE
        if (await _productRepository.ExistsByNameAsync(dto.Name))
        {
            throw new DuplicateProductException("El nombre del producto ya existe.");
        }

        var newProduct = new Product
        {
            Code = dto.Code,
            Name = dto.Name,
            Category = dto.Category,
            UnitPrice = dto.UnitPrice,
            Stock = dto.Stock
        };

        return await _productRepository.AddAsync(newProduct, cancellationToken);
    }
}