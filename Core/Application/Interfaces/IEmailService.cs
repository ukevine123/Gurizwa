using System.Threading.Tasks;

namespace Application.Interfaces
{
    public interface IEmailService
    {
        /// <param name="ccAdmin">Set to false for private messages, such as password reset links.</param>
        Task SendEmailAsync(string to, string subject, string htmlMessage, bool ccAdmin = true);
    }
}
