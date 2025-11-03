using Xunit;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using DisasterAlleviationFoundation.Data;
using DisasterAlleviationFoundation.Models;
using DisasterAlleviationFoundation.Services;

namespace DisasterAlleviationFoundation.Tests.IntegrationTests
{
    public class DatabaseIntegrationTests : IAsyncLifetime
    {
        private ApplicationDbContext _context;
        private UserService _userService;
        private DonationService _donationService;

        public async Task InitializeAsync()
        {
            // Use SQL Server LocalDB for integration testing
            var connectionString = "Server=(localdb)\\mssqllocaldb;Database=DAF_IntegrationTests;Trusted_Connection=true;TrustServerCertificate=true";

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlServer(connectionString)
                .Options;

            _context = new ApplicationDbContext(options);
            _userService = new UserService(_context);
            _donationService = new DonationService(_context);

            // Ensure database is clean and created
            await _context.Database.EnsureDeletedAsync();
            await _context.Database.EnsureCreatedAsync();
        }

        public async Task DisposeAsync()
        {
            await _context.Database.EnsureDeletedAsync();
            await _context.DisposeAsync();
        }

        [Fact]
        public async Task CompleteUserRegistrationWorkflow_ShouldWorkWithRealDatabase()
        {
            // Arrange
            var user = new User
            {
                FirstName = "Integration",
                LastName = "Test",
                Email = "integration.test@email.com",
                PasswordHash = "hashed_password_123",
                Role = "Donor",
                Phone = "1234567890",
                Address = "123 Integration Test Street",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            // Act - Create User
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Assert - Verify user was saved
            var savedUser = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == "integration.test@email.com");

            savedUser.Should().NotBeNull();
            savedUser.FirstName.Should().Be("Integration");
            savedUser.Role.Should().Be("Donor");
            savedUser.IsActive.Should().BeTrue();

            // Act - Create donation for the user
            var donation = new Donation
            {
                UserId = savedUser.Id,
                DonationType = "Money",
                Amount = 1500.75m,
                Category = "Emergency Relief",
                Description = "Integration test donation",
                IsAnonymous = false,
                Status = "Pending",
                DonatedAt = DateTime.UtcNow,
                PreferredLocation = "Test Location",
                SpecialInstructions = "Test instructions",
                Unit = "Rands"
            };

            _context.Donations.Add(donation);
            await _context.SaveChangesAsync();

            // Assert - Verify donation was linked to user
            var userDonations = await _context.Donations
                .Where(d => d.UserId == savedUser.Id)
                .ToListAsync();

            userDonations.Should().HaveCount(1);
            userDonations[0].Amount.Should().Be(1500.75m);
            userDonations[0].User.Email.Should().Be("integration.test@email.com");
        }

        [Fact]
        public async Task DonationStatistics_ShouldCalculateCorrectly()
        {
            // Arrange - Create multiple donations
            var user = new User
            {
                FirstName = "Stats",
                LastName = "Test",
                Email = "stats.test@email.com",
                PasswordHash = "hashed_password",
                Role = "Donor",
                Phone = "1234567890",
                Address = "123 Stats Street",
                IsActive = true
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var donations = new List<Donation>
            {
                new Donation { UserId = user.Id, DonationType = "Money", Amount = 1000.00m, Category = "Emergency Relief", Description = "Donation 1", DonatedAt = DateTime.UtcNow, PreferredLocation = "Loc1", SpecialInstructions = "Inst1", Unit = "Rands" },
                new Donation { UserId = user.Id, DonationType = "Money", Amount = 500.50m, Category = "Food Security", Description = "Donation 2", DonatedAt = DateTime.UtcNow, PreferredLocation = "Loc2", SpecialInstructions = "Inst2", Unit = "Rands" },
                new Donation { UserId = user.Id, DonationType = "Food", Amount = 0, Category = "Food Security", Description = "Food Donation", Quantity = 100, DonatedAt = DateTime.UtcNow, PreferredLocation = "Loc3", SpecialInstructions = "Inst3", Unit = "kg" }
            };

            _context.Donations.AddRange(donations);
            await _context.SaveChangesAsync();

            // Act - Calculate statistics
            var totalMonetary = _donationService.CalculateTotalDonations();
            var totalCount = _donationService.GetTotalDonationCount();
            var donationsByCategory = _donationService.GetDonationsByCategory();

            // Assert
            totalMonetary.Should().Be(1500.50m);
            totalCount.Should().Be(3);
            donationsByCategory.Should().HaveCount(2);
            donationsByCategory.Should().Contain(d => d.CategoryName == "Emergency Relief" && d.TotalAmount == 1000.00m);
            donationsByCategory.Should().Contain(d => d.CategoryName == "Food Security" && d.TotalAmount == 500.50m);
        }

        [Fact]
        public async Task ComplexQuery_WithJoinsAndGrouping_ShouldWork()
        {
            // Arrange
            var donor = new User
            {
                FirstName = "Donor",
                LastName = "User",
                Email = "donor@email.com",
                PasswordHash = "hashed",
                Role = "Donor",
                Phone = "1111111111",
                Address = "Donor Address",
                IsActive = true
            };

            var volunteer = new User
            {
                FirstName = "Volunteer",
                LastName = "User",
                Email = "volunteer@email.com",
                PasswordHash = "hashed",
                Role = "Volunteer",
                Phone = "2222222222",
                Address = "Volunteer Address",
                IsActive = true
            };

            _context.Users.AddRange(donor, volunteer);
            await _context.SaveChangesAsync();

            var donations = new List<Donation>
            {
                new Donation { UserId = donor.Id, DonationType = "Money", Amount = 1000.00m, Category = "Emergency Relief", Description = "Large donation", DonatedAt = DateTime.UtcNow, PreferredLocation = "Location A", SpecialInstructions = "None", Unit = "Rands" },
                new Donation { UserId = donor.Id, DonationType = "Money", Amount = 250.00m, Category = "Food Security", Description = "Small donation", DonatedAt = DateTime.UtcNow, PreferredLocation = "Location B", SpecialInstructions = "None", Unit = "Rands" },
                new Donation { UserId = volunteer.Id, DonationType = "Clothing", Amount = 0, Category = "Clothing", Description = "Clothes donation", Quantity = 50, DonatedAt = DateTime.UtcNow, PreferredLocation = "Location C", SpecialInstructions = "None", Unit = "items" }
            };

            _context.Donations.AddRange(donations);
            await _context.SaveChangesAsync();

            // Act - Complex query with joins and grouping
            var result = await _context.Donations
                .Include(d => d.User)
                .Where(d => d.DonationType == "Money")
                .GroupBy(d => new { d.User.Role, d.Category })
                .Select(g => new
                {
                    UserRole = g.Key.Role,
                    Category = g.Key.Category,
                    TotalAmount = g.Sum(d => d.Amount),
                    DonationCount = g.Count(),
                    AverageDonation = g.Average(d => d.Amount)
                })
                .ToListAsync();

            // Assert
            result.Should().HaveCount(2);
            result.Should().Contain(r => r.UserRole == "Donor" && r.Category == "Emergency Relief" && r.TotalAmount == 1000.00m);
            result.Should().Contain(r => r.UserRole == "Donor" && r.Category == "Food Security" && r.TotalAmount == 250.00m);
        }

        [Fact]
        public async Task Transaction_ShouldRollbackOnFailure()
        {
            // Arrange
            var user = new User
            {
                FirstName = "Transaction",
                LastName = "Test",
                Email = "transaction.test@email.com",
                PasswordHash = "hashed",
                Role = "Donor",
                Phone = "3333333333",
                Address = "Transaction Street",
                IsActive = true
            };

            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // Act - Add user successfully
                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                // Act - Try to add invalid donation (should fail)
                var invalidDonation = new Donation
                {
                    UserId = user.Id,
                    DonationType = "", // Invalid: empty donation type
                    Amount = 100.00m,
                    Category = "Test",
                    Description = "Invalid donation",
                    DonatedAt = DateTime.UtcNow,
                    PreferredLocation = "Test",
                    SpecialInstructions = "Test",
                    Unit = "Test"
                };

                _context.Donations.Add(invalidDonation);
                await _context.SaveChangesAsync(); // This should fail

                // If we reach here, commit (but we shouldn't)
                await transaction.CommitAsync();
            }
            catch (Exception)
            {
                // Expected: rollback the transaction
                await transaction.RollbackAsync();
            }

            // Assert - User should not exist because transaction was rolled back
            var savedUser = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == "transaction.test@email.com");

            savedUser.Should().BeNull(); // User should not exist due to rollback
        }

        [Fact]
        public async Task ConcurrentOperations_ShouldMaintainDataIntegrity()
        {
            // Arrange
            var user = new User
            {
                FirstName = "Concurrent",
                LastName = "User",
                Email = "concurrent@email.com",
                PasswordHash = "hashed",
                Role = "Donor",
                Phone = "4444444444",
                Address = "Concurrent Street",
                IsActive = true
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Act - Simulate concurrent donations
            var tasks = new List<Task>();
            for (int i = 0; i < 5; i++)
            {
                tasks.Add(Task.Run(async () =>
                {
                    using var taskContext = new ApplicationDbContext(
                        new DbContextOptionsBuilder<ApplicationDbContext>()
                            .UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=DAF_IntegrationTests;Trusted_Connection=true;TrustServerCertificate=true")
                            .Options);

                    var donation = new Donation
                    {
                        UserId = user.Id,
                        DonationType = "Money",
                        Amount = 100.00m,
                        Category = $"Category {Task.CurrentId}",
                        Description = $"Concurrent donation {Task.CurrentId}",
                        DonatedAt = DateTime.UtcNow,
                        PreferredLocation = "Any",
                        SpecialInstructions = "None",
                        Unit = "Rands"
                    };

                    taskContext.Donations.Add(donation);
                    await taskContext.SaveChangesAsync();
                }));
            }

            // Wait for all concurrent operations to complete
            await Task.WhenAll(tasks);

            // Assert - All donations should be saved correctly
            var userDonations = await _context.Donations
                .Where(d => d.UserId == user.Id)
                .ToListAsync();

            userDonations.Should().HaveCount(5);
            userDonations.Select(d => d.Amount).Sum().Should().Be(500.00m);
        }
    }
}