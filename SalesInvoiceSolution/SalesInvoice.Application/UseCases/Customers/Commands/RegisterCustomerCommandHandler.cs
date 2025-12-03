using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SalesInvoice.Application.Helpers;
using SalesInvoice.Domain.Entities;
using SalesInvoice.Domain.Interfaces.Repositories;
using SalesInvoice.Infrastructure.Exceptions;
using SalesInvoice.Infrastructure.Identity;

namespace SalesInvoice.Application.UseCases.Customers.Commands;

public class RegisterCustomerCommandHandler : IRequestHandler<RegisterCustomerCommand, int>
{
    private readonly ICustomerRepository _customerRepository;
    private readonly UserManager<ApplicationUser> _userManager;

    public RegisterCustomerCommandHandler(ICustomerRepository customerRepository, UserManager<ApplicationUser> userManager)
    {
        _customerRepository = customerRepository;
        _userManager = userManager;
    }

    public async Task<int> Handle(RegisterCustomerCommand request, CancellationToken cancellationToken)
    {
        var dto = request.CustomerDto;

        // 1. Validar Formato Cédula
        if (!CedulaHelper.IsValid(dto.Cedula))
        {
            throw new ArgumentException("El número de cédula ingresado no es válido.");
        }

        // 2. Validar CÉDULA en Clientes
        if (await _customerRepository.ExistsByCedulaAsync(dto.Cedula))
        {
            throw new DuplicateCustomerException("La cédula ya está registrada en Clientes.");
        }

        // 3. Validar CÉDULA en Usuarios
        if (await _userManager.Users.AnyAsync(u => u.Cedula == dto.Cedula, cancellationToken))
        {
            throw new DuplicateCustomerException("La cédula ya está registrada en Usuarios.");
        }

        // 4. Validar CORREO en Clientes
        if (await _customerRepository.ExistsByEmailAsync(dto.Email))
        {
            throw new DuplicateCustomerException("El correo ya está registrado en Clientes.");
        }

        // 5. Validar CORREO en Usuarios
        if (await _userManager.Users.AnyAsync(u => u.Email == dto.Email, cancellationToken))
        {
            throw new DuplicateCustomerException("El correo ya está registrado en Usuarios.");
        }

        var newCustomer = new Customer
        {
            Cedula = dto.Cedula,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Email = dto.Email,
            Address = dto.Address,
            Phone = dto.Phone
        };

        return await _customerRepository.AddAsync(newCustomer, cancellationToken);
    }
}