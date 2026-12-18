namespace GYMMANAGEMENTSYSTEM.Services
{
    public interface INotificationService
    {
        Task<bool> SendEmailAsync(string? toEmail, string subject, string body);
    }
}
