using SalesInvoice.Domain.Entities;
using SalesInvoice.Domain.Interfaces.Repositories;
using System.Net;
using System.Text.Json;

namespace SalesInvoice.API.Middleware
{
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionMiddleware> _logger;
        // Usamos IServiceScopeFactory para crear un scope nuevo y obtener el DbContext de forma segura
        private readonly IServiceScopeFactory _serviceScopeFactory; 

        public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger, IServiceScopeFactory serviceScopeFactory)
        {
            _next = next;
            _logger = logger;
            _serviceScopeFactory = serviceScopeFactory;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                // 1. PRIMERO: Guardar el error en la BD (Pase lo que pase con la respuesta HTTP)
                await LogExceptionToDatabaseAsync(context, ex);

                // 2. SEGUNDO: Intentar responder al cliente
                await HandleExceptionAsync(context, ex);
            }
        }

        private async Task LogExceptionToDatabaseAsync(HttpContext context, Exception ex)
        {
            try
            {
                // Crear un scope nuevo para obtener el repositorio (porque DbContext es Scoped y el Middleware es Singleton/Transient)
                using (var scope = _serviceScopeFactory.CreateScope())
                {
                    var errorLogRepository = scope.ServiceProvider.GetRequiredService<IErrorLogRepository>();

                    var routeData = context.GetRouteData();
                    var controller = routeData?.Values["controller"]?.ToString() ?? "Unknown";
                    var action = routeData?.Values["action"]?.ToString() ?? "Unknown";
                    
                    // Intentar obtener el usuario si es posible (puede ser null si falló la autenticación)
                    var userEmail = context.User?.Identity?.Name ?? "Anonymous";

                    var errorLog = new ErrorLog
                    {
                        Message = ex.Message,
                        Detail = ex.ToString(), // StackTrace completo
                        Controller = controller,
                        Method = action,
                        UserEmail = userEmail,
                        LoggedAt = DateTime.UtcNow
                    };

                    await errorLogRepository.AddAsync(errorLog);
                }
            }
            catch (Exception logEx)
            {
                // Si falla el guardado en BD, lo escribimos en el log de consola/archivo como respaldo crítico
                _logger.LogError(logEx, "CRITICAL: Failed to log exception to database.");
            }
        }

        private async Task HandleExceptionAsync(HttpContext context, Exception ex)
        {
            // Verificar si la respuesta ya empezó a enviarse
            if (context.Response.HasStarted)
            {
                _logger.LogWarning("The response has already started, the exception middleware will not be executed.");
                return; // No podemos hacer nada más, el cliente ya recibió parte de la respuesta
            }

            context.Response.ContentType = "application/json";
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

            var response = new 
            {
                success = false,
                message = "Ha ocurrido un error interno en el servidor. Por favor contacte a soporte.",
                // En desarrollo podrías querer enviar ex.Message, pero en producción es mejor ocultarlo
                errorDetails = ex.Message 
            };

            var json = JsonSerializer.Serialize(response);
            await context.Response.WriteAsync(json);
        }
    }
}