using Microsoft.EntityFrameworkCore;
using DisasterAlleviationFoundation.Data;
using DisasterAlleviationFoundation.Models;
using System.Security.Cryptography;
using System.Text;

namespace DisasterAlleviationFoundation.Services
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext _context;

        public UserService(ApplicationDbContext context)
        {
            _context = context;
        }

        public bool RegisterUser(User user)
        {
            try
            {
                // Validate required fields
                if (string.IsNullOrEmpty(user.FirstName) ||
                    string.IsNullOrEmpty(user.LastName) ||
                    string.IsNullOrEmpty(user.Email) ||
                    string.IsNullOrEmpty(user.PasswordHash) ||
                    string.IsNullOrEmpty(user.Phone) ||
                    string.IsNullOrEmpty(user.Address))
                {
                    return false;
                }

                // Validate email format
                if (!user.Email.Contains("@") || !user.Email.Contains("."))
                {
                    return false;
                }

                // Check if email already exists
                if (EmailExists(user.Email))
                {
                    return false;
                }

                // Validate and set role - handle null/empty roles
                if (string.IsNullOrEmpty(user.Role) || (user.Role != "Donor" && user.Role != "Volunteer"))
                {
                    user.Role = "Donor"; // Default to Donor
                }

                // Set timestamps
                user.CreatedAt = DateTime.UtcNow;
                user.IsActive = true;

                // Add to database
                _context.Users.Add(user);
                _context.SaveChanges();

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public User AuthenticateUser(string email, string password)
        {
            try
            {
                var user = _context.Users
                    .FirstOrDefault(u => u.Email == email && u.IsActive);

                if (user == null)
                    return null;

                // Verify password (in real app, use proper password hashing)
                var hashedInputPassword = HashPassword(password);
                if (user.PasswordHash == hashedInputPassword)
                {
                    user.LastLoginAt = DateTime.UtcNow;
                    _context.SaveChanges();
                    return user;
                }

                return null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public bool ValidatePasswordStrength(string password)
        {
            // Basic password strength validation
            if (string.IsNullOrEmpty(password) || password.Length < 6)
                return false;

            // Check for at least one uppercase, one lowercase, and one number
            var hasUpper = password.Any(char.IsUpper);
            var hasLower = password.Any(char.IsLower);
            var hasDigit = password.Any(char.IsDigit);

            return hasUpper && hasLower && hasDigit;
        }

        public bool EmailExists(string email)
        {
            return _context.Users.Any(u => u.Email == email);
        }

        private string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(password);
            var hash = sha256.ComputeHash(bytes);
            return Convert.ToBase64String(hash);
        }
    }
}