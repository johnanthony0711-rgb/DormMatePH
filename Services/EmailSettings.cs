
namespace DormMatePH.Services
{
    public class EmailSettings
    {
        public string SmtpServer { get; set; } = "smtp.gmail.com";

        public int Port { get; set; } = 587;

        public string SenderName { get; set; } = "DormMate PH";

        public string SenderEmail { get; set; } = string.Empty;

        public string Username { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        public bool UseSsl { get; set; } = true;
    }
}
