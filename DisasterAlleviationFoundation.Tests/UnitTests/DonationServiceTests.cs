using Xunit;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using DisasterAlleviationFoundation.Data;
using DisasterAlleviationFoundation.Models;
using DisasterAlleviationFoundation.Services;

namespace DisasterAlleviationFoundation.Tests.UnitTests
{
    public class DonationServiceTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly DonationService _donationService;

        public DonationServiceTests()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: $"DonationTest_DB_{Guid.NewGuid()}")
                .Options;

            _context = new ApplicationDbContext(options);
            _donationService = new DonationService(_context);

            _context.Database.EnsureCreated();
            SeedTestUser();
        }

        public void Dispose()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
        }

        private void SeedTestUser()
        {
            var user = new User
            {
                FirstName = "Test",
                LastName = "User",
                Email = "test@email.com",
                PasswordHash = "hashed_password",
                Role = "Donor",
                Phone = "1234567890",
                Address = "123 Test Street"
            };
            _context.Users.Add(user);
            _context.SaveChanges();
        }

        // Helper method to create valid donations with all required fields
        private Donation CreateValidDonation(string donationType = "Money", decimal amount = 100.00m, string description = "Test donation")
        {
            return new Donation
            {
                UserId = 1,
                DonationType = donationType,
                Amount = amount,
                Category = "Emergency Relief",
                Description = description,
                IsAnonymous = false,
                Status = "Pending",
                DonatedAt = DateTime.UtcNow,
                PreferredLocation = "Any location",
                SpecialInstructions = "No special instructions",
                Unit = donationType == "Money" ? "Rands" : "items"
            };
        }

        // ===== DONATION CREATION TESTS =====

        [Fact]
        public void AddDonation_WithValidMonetaryDonation_ShouldSucceed()
        {
            // Arrange
            var donation = CreateValidDonation("Money", 1000.50m, "Monetary donation for emergency relief");

            // Act
            var result = _donationService.AddDonation(donation);

            // Assert
            result.Should().BeTrue();

            var savedDonation = _context.Donations.FirstOrDefault(d => d.Description == "Monetary donation for emergency relief");
            savedDonation.Should().NotBeNull();
            savedDonation.Amount.Should().Be(1000.50m);
            savedDonation.DonationType.Should().Be("Money");
            savedDonation.Status.Should().Be("Pending");
        }

        [Fact]
        public void AddDonation_WithGoodsDonation_ShouldSucceed()
        {
            // Arrange
            var donation = CreateValidDonation("Food", 0, "Food donation for disaster victims");
            donation.Quantity = 100;
            donation.Unit = "kg";
            donation.IsAnonymous = true;
            donation.Status = "Received";

            // Act
            var result = _donationService.AddDonation(donation);

            // Assert
            result.Should().BeTrue();

            var savedDonation = _context.Donations.FirstOrDefault(d => d.Description == "Food donation for disaster victims");
            savedDonation.Should().NotBeNull();
            savedDonation.Quantity.Should().Be(100);
            savedDonation.Unit.Should().Be("kg");
            savedDonation.IsAnonymous.Should().BeTrue();
        }

        [Theory]
        [InlineData(0)]  // Zero amount for monetary donation
        [InlineData(-100)] // Negative amount
        public void AddDonation_WithInvalidAmount_ShouldFail(decimal amount)
        {
            // Arrange
            var donation = CreateValidDonation("Money", amount, "Test donation with invalid amount");

            // Act
            var result = _donationService.AddDonation(donation);

            // Assert
            result.Should().BeFalse();
        }

        [Theory]
        [InlineData("")] // Empty donation type
        [InlineData(null)] // Null donation type
        public void AddDonation_WithInvalidDonationType_ShouldFail(string donationType)
        {
            // Arrange
            var donation = CreateValidDonation();
            donation.DonationType = donationType;

            // Act
            var result = _donationService.AddDonation(donation);

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public void AddDonation_WithNonExistentUser_ShouldFail()
        {
            // Arrange
            var donation = CreateValidDonation();
            donation.UserId = 999; // Non-existent user

            // Act
            var result = _donationService.AddDonation(donation);

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public void AddAnonymousDonation_ShouldStoreCorrectly()
        {
            // Arrange
            var donation = CreateValidDonation("Money", 500.00m, "Anonymous donation");
            donation.IsAnonymous = true;

            // Act
            var result = _donationService.AddDonation(donation);

            // Assert
            result.Should().BeTrue();

            var savedDonation = _context.Donations.FirstOrDefault(d => d.Description == "Anonymous donation");
            savedDonation.Should().NotBeNull();
            savedDonation.IsAnonymous.Should().BeTrue();
        }

        // ===== DONATION CALCULATION TESTS =====

        [Fact]
        public void CalculateTotalDonations_ShouldReturnCorrectSum()
        {
            // Arrange
            var donations = new List<Donation>
            {
                CreateValidDonation("Money", 1000.00m, "Donation 1"),
                CreateValidDonation("Money", 500.50m, "Donation 2"),
                CreateValidDonation("Money", 250.25m, "Donation 3")
            };

            _context.Donations.AddRange(donations);
            _context.SaveChanges();

            // Act
            var total = _donationService.CalculateTotalDonations();

            // Assert
            total.Should().Be(1750.75m);
        }

        [Fact]
        public void CalculateTotalDonations_WithNoDonations_ShouldReturnZero()
        {
            // Act
            var total = _donationService.CalculateTotalDonations();

            // Assert
            total.Should().Be(0);
        }

        [Fact]
        public void CalculateTotalDonations_ShouldOnlyIncludeMonetaryDonations()
        {
            // Arrange
            var donations = new List<Donation>
            {
                CreateValidDonation("Money", 1000.00m, "Monetary donation"),
                CreateValidDonation("Food", 0, "Food donation"),
                CreateValidDonation("Clothing", 0, "Clothes donation")
            };

            _context.Donations.AddRange(donations);
            _context.SaveChanges();

            // Act
            var total = _donationService.CalculateTotalDonations();

            // Assert
            total.Should().Be(1000.00m); // Only monetary donations counted
        }

        // ===== DONATION QUERY TESTS =====

        [Fact]
        public void GetTotalDonationCount_ShouldReturnCorrectCount()
        {
            // Arrange
            var donations = new List<Donation>
            {
                CreateValidDonation("Money", 100.00m, "Donation 1"),
                CreateValidDonation("Food", 0, "Donation 2"),
                CreateValidDonation("Clothing", 0, "Donation 3")
            };

            _context.Donations.AddRange(donations);
            _context.SaveChanges();

            // Act
            var count = _donationService.GetTotalDonationCount();

            // Assert
            count.Should().Be(3);
        }

        [Fact]
        public void GetRecentDonations_ShouldReturnLatestDonations()
        {
            // Arrange
            var oldDate = DateTime.UtcNow.AddDays(-10);
            var recentDate = DateTime.UtcNow.AddHours(-1);

            var oldDonation = CreateValidDonation("Money", 100.00m, "Old Donation");
            oldDonation.DonatedAt = oldDate;

            var recentDonation = CreateValidDonation("Food", 0, "Recent Donation");
            recentDonation.DonatedAt = recentDate;
            recentDonation.Quantity = 50;
            recentDonation.Unit = "kg";

            _context.Donations.AddRange(new[] { oldDonation, recentDonation });
            _context.SaveChanges();

            // Act
            var recentDonations = _donationService.GetRecentDonations(1); // Last 1 day

            // Assert
            recentDonations.Should().HaveCount(1);
            recentDonations.First().Description.Should().Be("Recent Donation");
        }

        [Fact]
        public void GetDonationsByCategory_ShouldReturnCorrectGrouping()
        {
            // Arrange
            var donations = new List<Donation>
            {
                CreateValidDonation("Money", 500.00m, "Donation 1"),
                CreateValidDonation("Money", 300.00m, "Donation 2"),
                CreateValidDonation("Money", 200.00m, "Donation 3")
            };
            donations[2].Category = "Food Security"; // Change category for one donation

            _context.Donations.AddRange(donations);
            _context.SaveChanges();

            // Act
            var result = _donationService.GetDonationsByCategory();

            // Assert
            result.Should().NotBeNull();
            result.Should().HaveCount(2); // Two categories
            result.Should().Contain(r => r.CategoryName == "Emergency Relief" && r.TotalAmount == 800.00m);
            result.Should().Contain(r => r.CategoryName == "Food Security" && r.TotalAmount == 200.00m);
        }

        // ===== EDGE CASE TESTS =====

        [Fact]
        public void AddDonation_WithFutureDate_ShouldFail()
        {
            // Arrange
            var donation = CreateValidDonation("Money", 100.00m, "Future donation");
            donation.DonatedAt = DateTime.UtcNow.AddDays(1); // Future date

            // Act
            var result = _donationService.AddDonation(donation);

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public void AddDonation_WithSpecialCharacters_ShouldSucceed()
        {
            // Arrange
            var donation = CreateValidDonation("Medical", 0, "Medical supplies: Bandages, First-aid kits, Medicines");
            donation.Quantity = 50;
            donation.Unit = "kits";
            donation.PreferredLocation = "Hospital";
            donation.SpecialInstructions = "Keep in dry place";

            // Act
            var result = _donationService.AddDonation(donation);

            // Assert
            result.Should().BeTrue();
        }
    }
}