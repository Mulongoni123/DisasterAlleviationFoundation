using DisasterAlleviationFoundation.Models;

namespace DisasterAlleviationFoundation.Services
{
    public interface IUserService
    {
        bool RegisterUser(User user);
        User AuthenticateUser(string email, string password);
        bool ValidatePasswordStrength(string password);
        bool EmailExists(string email);
    }
}