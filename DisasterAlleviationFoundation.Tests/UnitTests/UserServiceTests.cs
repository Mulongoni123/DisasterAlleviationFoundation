using Xunit;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using DisasterAlleviationFoundation.Data;
using DisasterAlleviationFoundation.Models;
using DisasterAlleviationFoundation.Services;
using System.ComponentModel.DataAnnotations;

namespace DisasterAlleviationFoundation.Tests.UnitTests
{
    public class UserServiceTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly UserService _userService;

        public UserServiceTests()
        {
            // Use InMemory database instead of mocking DbContext
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: $"Test_DB_{Guid.NewGuid()}") // Unique name for each test
                .Options;

            _context = new ApplicationDbContext(options);
            _userService = new UserService(_context);

            // Ensure database is created
            _context.Database.EnsureCreated();
        }

        public void Dispose()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
        }

        // Helper method to create a valid user with all required fields
        private User CreateValidUser(string email = null, string role = "Donor")
        {
            return new User
            {
                FirstName = "John",
                LastName = "Doe",
                Email = email ?? $"test{Guid.NewGuid()}@email.com",
                PasswordHash = HashPassword("SecurePassword123!"),
                Role = role,
                Phone = "1234567890",
                Address = "123 Main Street",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
        }

        // ===== REGISTRATION TESTS =====

        [Fact]
        public void RegisterUser_WithValidData_ShouldCreateUser()
        {
            // Arrange
            var user = CreateValidUser("john.doe@email.com");

            // Act
            var result = _userService.RegisterUser(user);

            // Assert
            result.Should().BeTrue();

            // Verify user was actually saved to database
            var savedUser = _context.Users.FirstOrDefault(u => u.Email == "john.doe@email.com");
            savedUser.Should().NotBeNull();
            savedUser.FirstName.Should().Be("John");
            savedUser.Role.Should().Be("Donor");
            savedUser.Phone.Should().Be("1234567890");
            savedUser.Address.Should().Be("123 Main Street");
        }

        [Fact]
        public void RegisterUser_WithDuplicateEmail_ShouldFail()
        {
            // Arrange - Add a user first
            var existingUser = CreateValidUser("existing@email.com");
            _context.Users.Add(existingUser);
            _context.SaveChanges();

            var newUser = CreateValidUser("existing@email.com"); // Same email

            // Act
            var result = _userService.RegisterUser(newUser);

            // Assert
            result.Should().BeFalse();

            // Verify only one user with this email exists
            var usersWithEmail = _context.Users.Count(u => u.Email == "existing@email.com");
            usersWithEmail.Should().Be(1);
        }

        [Theory]
        [InlineData("", "Doe", "john@email.com", "1234567890", "123 Main St")] // Empty first name
        [InlineData("John", "", "john@email.com", "1234567890", "123 Main St")] // Empty last name
        [InlineData("John", "Doe", "", "1234567890", "123 Main St")] // Empty email
        [InlineData("John", "Doe", "invalid-email", "1234567890", "123 Main St")] // Invalid email format
        [InlineData("John", "Doe", "john@email.com", "", "123 Main St")] // Empty phone
        [InlineData("John", "Doe", "john@email.com", "1234567890", "")] // Empty address
        public void RegisterUser_WithInvalidData_ShouldFail(string firstName, string lastName, string email, string phone, string address)
        {
            // Arrange
            var user = new User
            {
                FirstName = firstName,
                LastName = lastName,
                Email = email,
                PasswordHash = "hashed_password",
                Role = "Donor",
                Phone = phone,
                Address = address
            };

            // Act
            var result = _userService.RegisterUser(user);

            // Assert
            result.Should().BeFalse();
        }

        [Theory]
        [InlineData("Admin")] // Invalid role - should default to Donor
        [InlineData("InvalidRole")] // Invalid role - should default to Donor
        [InlineData("")] // Empty role - should default to Donor
        [InlineData(null)] // Null role - should default to Donor
        public void RegisterUser_WithInvalidRole_ShouldDefaultToDonor(string invalidRole)
        {
            // Arrange
            var user = CreateValidUser();
            user.Role = invalidRole;

            // Act
            var result = _userService.RegisterUser(user);

            // Assert
            result.Should().BeTrue();
            user.Role.Should().Be("Donor"); // Should be forced to Donor
        }

        // ===== AUTHENTICATION TESTS =====

        [Fact]
        public void AuthenticateUser_WithValidCredentials_ShouldReturnUser()
        {
            // Arrange
            var testUser = CreateValidUser("test@email.com");
            testUser.PasswordHash = HashPassword("correct_password");

            _context.Users.Add(testUser);
            _context.SaveChanges();

            // Act
            var result = _userService.AuthenticateUser("test@email.com", "correct_password");

            // Assert
            result.Should().NotBeNull();
            result.Email.Should().Be("test@email.com");
            result.IsActive.Should().BeTrue();
        }

        [Fact]
        public void AuthenticateUser_WithInvalidPassword_ShouldReturnNull()
        {
            // Arrange
            var testUser = CreateValidUser("test@email.com");
            testUser.PasswordHash = HashPassword("correct_password");

            _context.Users.Add(testUser);
            _context.SaveChanges();

            // Act
            var result = _userService.AuthenticateUser("test@email.com", "wrong_password");

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public void AuthenticateUser_WithNonExistentEmail_ShouldReturnNull()
        {
            // Act
            var result = _userService.AuthenticateUser("nonexistent@email.com", "password");

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public void AuthenticateUser_WithInactiveUser_ShouldReturnNull()
        {
            // Arrange
            var inactiveUser = CreateValidUser("inactive@email.com");
            inactiveUser.PasswordHash = HashPassword("password");
            inactiveUser.IsActive = false;

            _context.Users.Add(inactiveUser);
            _context.SaveChanges();

            // Act
            var result = _userService.AuthenticateUser("inactive@email.com", "password");

            // Assert
            result.Should().BeNull();
        }

        // ===== PASSWORD SECURITY TESTS =====

        [Fact]
        public void HashPassword_ShouldNotStorePlainText()
        {
            // Arrange
            var plainPassword = "MySecurePassword123!";

            // Act
            var hashedPassword = HashPassword(plainPassword);

            // Assert
            hashedPassword.Should().NotBe(plainPassword);
            hashedPassword.Should().NotBeNullOrEmpty();
        }

        [Theory]
        [InlineData("short")] // Too short
        [InlineData("")] // Empty
        [InlineData("nouppercase123!")] // No uppercase
        [InlineData("NOLOWERCASE123!")] // No lowercase  
        [InlineData("NoNumbers!!!")] // No numbers
        public void ValidatePassword_WithWeakPassword_ShouldFail(string weakPassword)
        {
            // Act
            var isValid = _userService.ValidatePasswordStrength(weakPassword);

            // Assert
            isValid.Should().BeFalse();
        }

        [Theory]
        [InlineData("SecurePassword123!")]
        [InlineData("AnotherValid1!")]
        [InlineData("Test123456!")]
        public void ValidatePassword_WithStrongPassword_ShouldPass(string strongPassword)
        {
            // Act
            var isValid = _userService.ValidatePasswordStrength(strongPassword);

            // Assert
            isValid.Should().BeTrue();
        }

        // ===== EMAIL VALIDATION TESTS =====

        [Fact]
        public void EmailExists_WithExistingEmail_ShouldReturnTrue()
        {
            // Arrange
            var user = CreateValidUser("exists@email.com");
            _context.Users.Add(user);
            _context.SaveChanges();

            // Act
            var exists = _userService.EmailExists("exists@email.com");

            // Assert
            exists.Should().BeTrue();
        }

        [Fact]
        public void EmailExists_WithNonExistingEmail_ShouldReturnFalse()
        {
            // Act
            var exists = _userService.EmailExists("nonexistent@email.com");

            // Assert
            exists.Should().BeFalse();
        }

        // ===== EDGE CASE TESTS =====

        [Fact]
        public void RegisterUser_WithVeryLongData_ShouldHandleGracefully()
        {
            // Arrange
            var user = CreateValidUser();
            user.FirstName = new string('A', 100); // Very long first name
            user.LastName = new string('B', 100);  // Very long last name
            user.Address = new string('C', 500);   // Very long address

            // Act
            var result = _userService.RegisterUser(user);

            // Assert
            result.Should().BeTrue();
        }

        [Fact]
        public void RegisterUser_WithSpecialCharacters_ShouldWork()
        {
            // Arrange
            var user = CreateValidUser("test.special+chars@email.com");
            user.FirstName = "John-O'Malley";
            user.LastName = "Doe-Smith";
            user.Address = "123 Main St, Apt #4B";

            // Act
            var result = _userService.RegisterUser(user);

            // Assert
            result.Should().BeTrue();
        }

        private static string HashPassword(string password)
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var bytes = System.Text.Encoding.UTF8.GetBytes(password);
            var hash = sha256.ComputeHash(bytes);
            return Convert.ToBase64String(hash);
        }
    }
}