namespace GYMMANAGEMENTSYSTEM.Services
{
    public class NotificationService : INotificationService
    {
        private readonly IEmailService emailService;
        private readonly ILogger<NotificationService> logger;

        public NotificationService(IEmailService emailService, ILogger<NotificationService> logger)
        {
            this.emailService = emailService;
            this.logger = logger;
        }

        public async Task<bool> SendEmailAsync(string? toEmail, string subject, string body)
        {
            if (string.IsNullOrWhiteSpace(toEmail))
            {
                return false;
            }

            try
            {
                await emailService.SendEmailAsync(toEmail, subject, body);
                return true;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Unable to send {Subject} email to {Recipient}.", subject, toEmail);
                return false;
            }
        }
    }
}
