using System.Threading.Tasks;

namespace RentACarPortal.Services
{
        //the rest of the app only knows this, so gmail can be swapped for something else
        public interface IEmailSender
        {
        Task SendAsync(string to, string subject, string body);
        }
}
