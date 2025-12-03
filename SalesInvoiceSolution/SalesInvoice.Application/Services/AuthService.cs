using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SalesInvoice.Application.DTOs.Auth;
using SalesInvoice.Domain.Interfaces.Repositories;
using SalesInvoice.Infrastructure.Identity;
using System.Security.Claims;
using System.Text;

namespace SalesInvoice.Application.Services
{
    public class AuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IConfiguration _configuration;
        private readonly ICustomerRepository _customerRepository;

        public AuthService(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, IConfiguration configuration, ICustomerRepository customerRepository)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _configuration = configuration;
            _customerRepository = customerRepository;
        }

        public async Task<(bool Success, string Message)> RegisterAsync(RegisterDto dto)
        {
            // 1. Validación de formato de cédula
            if (!ValidarCedula(dto.Cedula))
                return (false, "El número de cédula ingresado no es válido.");

            // 2. Validación en Identity (Usuarios del sistema)
            var existingUserByEmail = await _userManager.FindByEmailAsync(dto.Email);
            if (existingUserByEmail != null)
                return (false, "El correo ya está registrado."); // Error específico de correo

            var existingUserByCedula = await _userManager.Users
                .FirstOrDefaultAsync(u => u.Cedula == dto.Cedula);

            if (existingUserByCedula != null)
                return (false, "La cédula ya está registrada."); // Error específico de cédula

            // 3. Validación Cruzada en Customers (Clientes) - SEPARADA

            // A. Verificar solo Cédula en Clientes
            if (await _customerRepository.ExistsByCedulaAsync(dto.Cedula))
                return (false, "La cédula ya está registrada en la base de datos de Clientes.");

            // B. Verificar solo Email en Clientes
            if (await _customerRepository.ExistsByEmailAsync(dto.Email))
                return (false, "El correo ya está registrado en la base de datos de Clientes.");

            // Si pasa todo, creamos el usuario
            var user = new ApplicationUser
            {
                Email = dto.Email,
                UserName = dto.Email,
                Cedula = dto.Cedula
            };

            var result = await _userManager.CreateAsync(user, dto.Password);

            if (!result.Succeeded)
                return (false, string.Join(" ", result.Errors.Select(e => e.Description)));

            await _userManager.AddToRoleAsync(user, "Usuario");

            return (true, "Registro exitoso.");
        }

        public async Task<(bool Success, string Message, string Token)> LoginAsync(LoginDto dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
                return (false, "Usuario no encontrado", null);

            if (await _userManager.IsLockedOutAsync(user))
                return (false, "Usuario bloqueado. Por favor contacte al administrador.", null);

            var result = await _signInManager.CheckPasswordSignInAsync(user, dto.Password, lockoutOnFailure: true);

            if (!result.Succeeded)
            {
                if (await _userManager.IsLockedOutAsync(user))
                    return (false, "Usuario bloqueado tras varios intentos fallidos. Contacte al administrador.", null);

                return (false, "Credenciales incorrectas. Intente de nuevo.", null);
            }

            var roles = await _userManager.GetRolesAsync(user);

            var claims = new List<Claim>
            {
                new Claim(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub, user.Id),
                new Claim(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Email, user.Email),
                new Claim(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Name, user.UserName)
            };

            claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:SecretKey"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Issuer = _configuration["Jwt:Issuer"],
                Audience = _configuration["Jwt:Audience"],
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddHours(1),
                SigningCredentials = creds
            };

            var tokenHandler = new JsonWebTokenHandler();
            string token = tokenHandler.CreateToken(tokenDescriptor);

            return (true, "Login exitoso", token);
        }

        public async Task LogoutAsync()
        {
            await _signInManager.SignOutAsync();
        }

        public async Task<(bool Success, string Message)> AssignRoleAsync(string userEmail, string role)
        {
            var user = await _userManager.FindByEmailAsync(userEmail);
            if (user == null)
                return (false, "Usuario no encontrado");

            var currentRoles = await _userManager.GetRolesAsync(user);

            var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
            if (!removeResult.Succeeded)
                return (false, "Error al quitar roles previos");

            var addResult = await _userManager.AddToRoleAsync(user, role);
            if (!addResult.Succeeded)
                return (false, $"Error al asignar rol '{role}'");

            if (role == "Admin")
            {
                user.LockoutEnabled = false;
            }
            else if (role == "Usuario")
            {
                user.LockoutEnabled = true;
            }

            await _userManager.UpdateAsync(user);

            return (true, $"Rol '{role}' asignado y LockoutEnabled ajustado para el usuario '{userEmail}'");
        }

        public async Task<ApplicationUser?> GetUserByIdAsync(string userId)
        {
            return await _userManager.FindByIdAsync(userId);
        }

        public async Task<(ApplicationUser? User, IList<string> Roles)> GetUserAndRolesByIdAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return (null, new List<string>());

            var roles = await _userManager.GetRolesAsync(user);
            return (user, roles);
        }

        public async Task<List<ApplicationUser>> GetAllUsersAsync()
        {
            return await _userManager.Users
                .Where(u => u.Email.ToLower() != "admin@gmail.com")
                .ToListAsync();
        }

        public async Task<List<object>> GetAllUsersWithRolesAsync()
        {
            var users = _userManager.Users
                .Where(u => u.Email.ToLower() != "admin@gmail.com")
                .ToList();

            var result = new List<object>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                var role = roles.FirstOrDefault() ?? "Sin Rol";

                result.Add(new
                {
                    user.Id,
                    user.Email,
                    user.Cedula,
                    user.UserName,
                    IsBlocked = user.LockoutEnd.HasValue,
                    user.AccessFailedCount,
                    Role = role
                });
            }

            return result;
        }

        public async Task<(bool Success, string Message)> UpdateUserAsync(string userId, string email, string cedula, string concurrencyStamp, string role, string? newPassword = null)
        {
            // 1. Validaciones Básicas
            if (!ValidarCedula(cedula)) return (false, "Cédula inválida.");

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return (false, "Usuario no encontrado.");

            // 2. Validar Concurrencia
            if (!string.IsNullOrEmpty(concurrencyStamp) && user.ConcurrencyStamp != concurrencyStamp)
                return (false, "El usuario fue modificado por otro proceso. Recargue la página.");

            // 3. Validar Duplicados en USUARIOS (excluyendo al actual)
            var existingEmail = await _userManager.FindByEmailAsync(email);
            if (existingEmail != null && existingEmail.Id != userId) return (false, "El correo ya está en uso por otro usuario.");

            var existingCedula = await _userManager.Users.FirstOrDefaultAsync(u => u.Cedula == cedula && u.Id != userId);
            if (existingCedula != null) return (false, "La cédula ya está en uso por otro usuario.");

            // 4. Validar Duplicados en CLIENTES (¡NUEVO!)
            // Aquí no excluimos ID porque Clientes y Usuarios son tablas distintas. 
            // Si la cédula existe en clientes, NO se puede usar en usuarios (regla de unicidad global).
            if (await _customerRepository.ExistsByCedulaAsync(cedula))
                return (false, "La cédula ya está registrada en un Cliente existente.");

            if (await _customerRepository.ExistsByEmailAsync(email))
                return (false, "El correo ya está registrado en un Cliente existente.");

            // 5. Actualizar Datos
            user.Email = email;
            user.UserName = email;
            user.Cedula = cedula;

            if (role == "Admin")
            {
                user.LockoutEnabled = false;
                user.LockoutEnd = null;
            }
            else
            {
                user.LockoutEnabled = true;
            }

            // 6. Actualizar Contraseña (Si aplica)
            if (!string.IsNullOrWhiteSpace(newPassword))
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var passResult = await _userManager.ResetPasswordAsync(user, token, newPassword);
                if (!passResult.Succeeded) return (false, string.Join(", ", passResult.Errors.Select(e => e.Description)));
            }

            // 7. Guardar Usuario
            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded) return (false, string.Join(", ", updateResult.Errors.Select(e => e.Description)));

            // 8. Actualizar Rol
            if (!string.IsNullOrEmpty(role))
            {
                var currentRoles = await _userManager.GetRolesAsync(user);
                if (!currentRoles.Contains(role))
                {
                    await _userManager.RemoveFromRolesAsync(user, currentRoles);
                    await _userManager.AddToRoleAsync(user, role);
                }
            }

            return (true, "Usuario actualizado correctamente.");
        }

        public async Task<(bool Success, string Message)> DeleteUserAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return (false, "Usuario no encontrado.");

            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
                return (false, string.Join(" ", result.Errors.Select(e => e.Description)));

            return (true, "Usuario eliminado correctamente.");
        }

        public async Task<(bool Success, string Message)> ToggleLockoutAsync(string userId, bool lockUser)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return (false, "Usuario no encontrado.");

            if (lockUser)
            {
                await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
                return (true, "Usuario bloqueado correctamente.");
            }
            else
            {
                await _userManager.SetLockoutEndDateAsync(user, null);
                await _userManager.ResetAccessFailedCountAsync(user);
                return (true, "Usuario desbloqueado correctamente.");
            }
        }

        public async Task<IList<string>> GetRolesAsync(ApplicationUser user)
        {
            return await _userManager.GetRolesAsync(user);
        }

        public async Task<(bool Success, string Message)> RegisterWithRoleAsync(RegisterWithRoleDto dto)
        {
            if (!ValidarCedula(dto.Cedula))
                return (false, "El número de cédula ingresado no es válido.");

            var existingUserByEmail = await _userManager.FindByEmailAsync(dto.Email);
            if (existingUserByEmail != null)
                return (false, "El correo ya está registrado.");

            var existingUserByCedula = await _userManager.Users
                .FirstOrDefaultAsync(u => u.Cedula == dto.Cedula);

            if (existingUserByCedula != null)
                return (false, "La cédula ya está registrada.");

            // --- VALIDACIÓN SEPARADA EN CUSTOMERS ---
            if (await _customerRepository.ExistsByCedulaAsync(dto.Cedula))
                return (false, "La cédula ya está registrada en Clientes.");

            if (await _customerRepository.ExistsByEmailAsync(dto.Email))
                return (false, "El correo ya está registrado en Clientes.");
            // ----------------------------------------

            var user = new ApplicationUser
            {
                Email = dto.Email,
                UserName = dto.Email,
                Cedula = dto.Cedula
            };

            var result = await _userManager.CreateAsync(user, dto.Password);

            if (!result.Succeeded)
                return (false, string.Join(" ", result.Errors.Select(e => e.Description)));

            await _userManager.AddToRoleAsync(user, dto.Role);

            // ... lógica de bloqueo ...

            return (true, "Usuario registrado exitosamente.");
        }

        // --- MÉTODO PRIVADO PARA VALIDACIÓN DE CÉDULA ---
        private bool ValidarCedula(string cedula)
        {
            // 1. Validar que no sea nula y tenga 10 caracteres
            if (string.IsNullOrEmpty(cedula) || cedula.Length != 10)
            {
                return false;
            }

            // 2. Validar que solo contenga números
            if (!long.TryParse(cedula, out _))
            {
                return false;
            }

            // 3. Validar el código de provincia (dos primeros dígitos)
            // Ecuador tiene 24 provincias. Se acepta 30 para extranjeros en algunos sistemas antiguos, 
            // pero lo estándar es 1-24. Ajusta si tu sistema permite códigos especiales.
            int provincia = int.Parse(cedula.Substring(0, 2));
            if (provincia < 1 || (provincia > 24 && provincia != 30))
            {
                return false;
            }

            // 4. Validar el tercer dígito (debe ser menor a 6 para personas naturales)
            int tercerDigito = int.Parse(cedula.Substring(2, 1));
            if (tercerDigito >= 6)
            {
                return false; // Cédulas de personas jurídicas o públicas tienen otro formato (3er digito 6 o 9)
            }

            // 5. Algoritmo de validación (Módulo 10)
            int total = 0;
            int[] coeficientes = { 2, 1, 2, 1, 2, 1, 2, 1, 2 };

            for (int i = 0; i < coeficientes.Length; i++)
            {
                int valor = int.Parse(cedula[i].ToString()) * coeficientes[i];
                total += (valor >= 10) ? valor - 9 : valor;
            }

            int digitoVerificadorCalculado = total % 10 == 0 ? 0 : 10 - (total % 10);
            int digitoVerificadorReal = int.Parse(cedula[9].ToString());

            return digitoVerificadorCalculado == digitoVerificadorReal;
        }
    }
}