using Xunit;
using FluentAssertions;
using System.ComponentModel.DataAnnotations;
using DisasterAlleviationFoundation.Models;

namespace DisasterAlleviationFoundation.Tests.UnitTests
{
    public class UserModelValidationTests
    {
        [Theory]
        [InlineData("test@email.com", true)]
        [InlineData("invalid-email", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void User_EmailValidation_ShouldWork(string email, bool expectedIsValid)
        {
            // Arrange
            var user = new User
            {
                Email = email,
                FirstName = "Test",
                LastName = "User",
                PasswordHash = "hashed_password_123",
                Role = "Donor"
            };

            var context = new ValidationContext(user);
            var results = new List<ValidationResult>();

            // Act
            var isValid = Validator.TryValidateObject(user, context, results, true);

            // Assert
            isValid.Should().Be(expectedIsValid);

            if (!expectedIsValid)
            {
                results.Should().NotBeEmpty();
            }
        }

        [Theory]
        [InlineData("Donor", true)]
        [InlineData("Volunteer", true)]
        [InlineData("Admin", true)] // Your current code allows Admin, so test should reflect that
        [InlineData("", false)]
        [InlineData(null, false)]
        public void User_RoleValidation_ShouldWork(string role, bool expectedIsValid)
        {
            // Arrange
            var user = new User
            {
                Role = role,
                FirstName = "Test",
                LastName = "User",
                Email = "test@email.com",
                PasswordHash = "hashed_password_123"
            };

            var context = new ValidationContext(user);
            var results = new List<ValidationResult>();

            // Act
            var isValid = Validator.TryValidateObject(user, context, results, true);

            // Assert
            isValid.Should().Be(expectedIsValid);
        }

        [Fact]
        public void User_WithAllRequiredFields_ShouldBeValid()
        {
            // Arrange
            var user = new User
            {
                FirstName = "John",
                LastName = "Doe",
                Email = "john.doe@email.com",
                PasswordHash = "hashed_password_123",
                Role = "Donor"
            };

            var context = new ValidationContext(user);
            var results = new List<ValidationResult>();

            // Act
            var isValid = Validator.TryValidateObject(user, context, results, true);

            // Assert
            isValid.Should().BeTrue();
            results.Should().BeEmpty();
        }

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        public void User_WithMissingFirstName_ShouldBeInvalid(string firstName)
        {
            // Arrange
            var user = new User
            {
                FirstName = firstName,
                LastName = "Doe",
                Email = "john.doe@email.com",
                PasswordHash = "hashed_password_123",
                Role = "Donor"
            };

            var context = new ValidationContext(user);
            var results = new List<ValidationResult>();

            // Act
            var isValid = Validator.TryValidateObject(user, context, results, true);

            // Assert
            isValid.Should().BeFalse();
            results.Should().Contain(r => r.MemberNames.Contains("FirstName"));
        }
    }
}