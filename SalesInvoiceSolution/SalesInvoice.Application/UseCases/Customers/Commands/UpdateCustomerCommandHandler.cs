using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SalesInvoice.Application.Helpers;
using SalesInvoice.Domain.Interfaces.Repositories;
using SalesInvoice.Infrastructure.Exceptions;
using SalesInvoice.Infrastructure.Identity;

namespace SalesInvoice.Application.UseCases.Customers.Commands;

public class UpdateCustomerCommandHandler : IRequestHandler<UpdateCustomerCommand, bool>
{
    private readonly ICustomerRepository _customerRepository;
    private readonly UserManager<ApplicationUser> _userManager;

    public UpdateCustomerCommandHandler(ICustomerRepository customerRepository, UserManager<ApplicationUser> userManager)
    {
        _customerRepository = customerRepository;
        _userManager = userManager;
    }

    public async Task<bool> Handle(UpdateCustomerCommand request, CancellationToken cancellationToken)
    {
        var dto = request.CustomerDto;

        // 1. Validar Formato Cédula
        if (!CedulaHelper.IsValid(dto.Cedula))
        {
            throw new ArgumentException("El número de cédula ingresado no es válido.");
        }

        var existingCustomer = await _customerRepository.GetByIdAsync(dto.CustomerId);
        if (existingCustomer == null) return false;

        // 2. Validar CÉDULA en Clientes (Excluyendo actual)
        if (await _customerRepository.ExistsByCedulaExcludingIdAsync(dto.Cedula, dto.CustomerId, cancellationToken))
        {
            throw new DuplicateCustomerException("La cédula ya está en uso por otro cliente.");
        }

        // 3. Validar CÉDULA en Usuarios (Unicidad Global)
        if (await _userManager.Users.AnyAsync(u => u.Cedula == dto.Cedula, cancellationToken))
        {
            throw new DuplicateCustomerException("La cédula ya está en uso por un usuario del sistema.");
        }

        // 4. Validar CORREO en Clientes (Excluyendo actual)
        if (await _customerRepository.ExistsByEmailExcludingIdAsync(dto.Email, dto.CustomerId, cancellationToken))
        {
            throw new DuplicateCustomerException("El correo ya está en uso por otro cliente.");
        }

        // 5. Validar CORREO en Usuarios
        if (await _userManager.Users.AnyAsync(u => u.Email == dto.Email, cancellationToken))
        {
            throw new DuplicateCustomerException("El correo ya está en uso por un usuario del sistema.");
        }

        // Manejo de concurrencia
        byte[] rowVersionBytes;
        try
        {
            rowVersionBytes = Convert.FromBase64String(dto.RowVersion);
        }
        catch
        {
            throw new ArgumentException("El token de concurrencia (RowVersion) no es válido.");
        }

        existingCustomer.Cedula = dto.Cedula;
        existingCustomer.FirstName = dto.FirstName;
        existingCustomer.LastName = dto.LastName;
        existingCustomer.Email = dto.Email;
        existingCustomer.Address = dto.Address;
        existingCustomer.Phone = dto.Phone;

        return await _customerRepository.UpdateAsync(existingCustomer, rowVersionBytes);
    }
}