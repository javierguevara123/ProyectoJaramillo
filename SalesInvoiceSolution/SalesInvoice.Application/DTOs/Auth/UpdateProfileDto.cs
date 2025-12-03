namespace SalesInvoice.Application.DTOs.Auth
{
    public class UpdateProfileDto
    {
        public string Email { get; set; } = string.Empty;
        public string Cedula { get; set; } = string.Empty;
        public string ConcurrencyStamp { get; set; } = string.Empty;
    }

    public class ChangeOwnPasswordDto
    {
        public string NewPassword { get; set; } = string.Empty;
    }
}
