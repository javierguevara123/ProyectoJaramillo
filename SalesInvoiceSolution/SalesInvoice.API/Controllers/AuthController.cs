using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesInvoice.Application.DTOs.Auth;
using SalesInvoice.Application.Services;
using System.Security.Claims; // Necesario para leer el Token (User.FindFirst)

namespace SalesInvoice.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AuthService _authService;

        public AuthController(AuthService authService)
        {
            _authService = authService;
        }

        // --- ENDPOINTS PÚBLICOS ---

        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDto dto)
        {
            var result = await _authService.RegisterAsync(dto);

            if (result.Success)
                return Ok(new { success = true, message = result.Message });

            // Devolvemos el mensaje exacto del servicio ("La cédula ya existe...", etc.)
            return BadRequest(new { success = false, message = result.Message });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDto dto)
        {
            var result = await _authService.LoginAsync(dto);

            if (!result.Success)
                return Unauthorized(new { success = false, message = result.Message });

            return Ok(new
            {
                success = true,
                message = result.Message,
                token = result.Token
            });
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await _authService.LogoutAsync();
            return Ok(new { message = "Logged out" });
        }

        // --- ENDPOINTS DE PERFIL PERSONAL (PARA QUE EL USUARIO SE AUTO-GESTIONE) ---

        [HttpGet("profile")]
        [Authorize] // Cualquier usuario autenticado
        public async Task<IActionResult> GetMyProfile()
        {
            // Obtener ID desde el token
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var (user, roles) = await _authService.GetUserAndRolesByIdAsync(userId);
            if (user == null) return NotFound("Usuario no encontrado");

            return Ok(new
            {
                user.Id,
                user.Email,
                user.Cedula,
                user.UserName,
                concurrencyStamp = user.ConcurrencyStamp, // Vital para updates
                role = roles.FirstOrDefault() ?? "Sin rol"
            });
        }

        [HttpPut("profile")]
        [Authorize]
        public async Task<IActionResult> UpdateMyProfile([FromBody] UpdateProfileDto dto)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            // Obtener datos actuales para conservar el rol
            var (currentUser, roles) = await _authService.GetUserAndRolesByIdAsync(userId);
            if (currentUser == null) return NotFound();

            var currentRole = roles.FirstOrDefault() ?? "Usuario";

            // Usamos el servicio de actualización general
            var result = await _authService.UpdateUserAsync(
                userId,
                dto.Email,
                dto.Cedula,
                dto.ConcurrencyStamp,
                currentRole,
                null // No cambiamos password aquí
            );

            return result.Success
                ? Ok(new { success = true, message = result.Message })
                : BadRequest(new { success = false, message = result.Message });
        }

        [HttpPut("change-password")]
        [Authorize]
        public async Task<IActionResult> ChangeMyPassword([FromBody] ChangeOwnPasswordDto dto)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var (currentUser, roles) = await _authService.GetUserAndRolesByIdAsync(userId);
            if (currentUser == null) return NotFound();

            // Actualizamos con la nueva contraseña
            var result = await _authService.UpdateUserAsync(
                userId,
                currentUser.Email,
                currentUser.Cedula,
                currentUser.ConcurrencyStamp,
                roles.FirstOrDefault() ?? "Usuario",
                dto.NewPassword
            );

            return result.Success
                ? Ok(new { success = true, message = "Contraseña actualizada correctamente" })
                : BadRequest(new { success = false, message = result.Message });
        }

        // --- ENDPOINTS DE ADMINISTRADOR (GESTIÓN DE TERCEROS) ---

        [HttpPut("assign-role")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AssignRole([FromBody] AssignRoleDto dto)
        {
            var result = await _authService.AssignRoleAsync(dto.Email, dto.Role);
            return result.Success ? Ok(result.Message) : BadRequest(result.Message);
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetById(string id)
        {
            var (user, roles) = await _authService.GetUserAndRolesByIdAsync(id);
            if (user == null) return NotFound("Usuario no encontrado");

            return Ok(new
            {
                user.Id,
                user.Email,
                user.Cedula,
                user.UserName,
                user.LockoutEnabled,
                user.AccessFailedCount,
                concurrencyStamp = user.ConcurrencyStamp,
                role = roles.FirstOrDefault() ?? "Sin rol"
            });
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAll()
        {
            var users = await _authService.GetAllUsersWithRolesAsync();
            return Ok(users);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(string id, [FromBody] UpdateUserDto dto)
        {
            // Aquí también capturamos el mensaje específico del servicio
            var result = await _authService.UpdateUserAsync(id, dto.Email, dto.Cedula, dto.ConcurrencyStamp, dto.Role, dto.NewPassword);

            return result.Success
                ? Ok(new { success = true, message = result.Message })
                : BadRequest(new { success = false, message = result.Message });
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(string id)
        {
            var result = await _authService.DeleteUserAsync(id);
            return result.Success ? Ok(result.Message) : BadRequest(result.Message);
        }

        [HttpPost("lockout/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ToggleLockout(string id, [FromQuery] bool lockUser)
        {
            var result = await _authService.ToggleLockoutAsync(id, lockUser);
            return result.Success ? Ok(result.Message) : BadRequest(result.Message);
        }

        [HttpGet("usuarios")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetOnlyUsers()
        {
            var allUsers = await _authService.GetAllUsersAsync();
            var usersOnly = new List<object>(); // Usamos object anónimo para filtrar campos

            foreach (var user in allUsers)
            {
                var roles = await _authService.GetRolesAsync(user);
                if (roles.Contains("Usuario"))
                {
                    usersOnly.Add(new
                    {
                        user.Id,
                        user.Email,
                        user.Cedula,
                        user.UserName,
                        IsBlocked = user.LockoutEnd.HasValue,
                        user.AccessFailedCount
                    });
                }
            }
            return Ok(usersOnly);
        }

        [HttpPost("register-role")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> RegisterWithRole(RegisterWithRoleDto dto)
        {
            var result = await _authService.RegisterWithRoleAsync(dto);

            if (result.Success)
                return Ok(new { success = true, message = result.Message });

            // Devolvemos el objeto de error estándar
            return BadRequest(new { success = false, message = result.Message });
        }
    }
}