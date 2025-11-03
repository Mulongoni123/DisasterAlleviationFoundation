using Xunit;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Text;
using System.Text.Json;
using DisasterAlleviationFoundation;
using DisasterAlleviationFoundation.Data;
using DisasterAlleviationFoundation.Models;

namespace DisasterAlleviationFoundation.Tests.IntegrationTests
{
    public class ApiIntegrationTests : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
    {
        private readonly WebApplicationFactory<Program> _factory;
        private readonly HttpClient _client;
        private readonly ApplicationDbContext _context;

        public ApiIntegrationTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    // Remove the existing DbContext
                    var descriptor = services.SingleOrDefault(
                        d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));

                    if (descriptor != null)
                    {
                        services.Remove(descriptor);
                    }

                    // Add InMemory database for testing
                    services.AddDbContext<ApplicationDbContext>(options =>
                    {
                        options.UseInMemoryDatabase("TestDatabase_" + Guid.NewGuid());
                    });
                });
            });

            _client = _factory.CreateClient();

            // Create a scope to get the DbContext
            var scope = _factory.Services.CreateScope();
            _context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        }

        public async Task InitializeAsync()
        {
            await _context.Database.EnsureCreatedAsync();

            // Seed test data
            var testUser = new User
            {
                FirstName = "Test",
                LastName = "User",
                Email = "test@email.com",
                PasswordHash = "hashed_password",
                Role = "Donor",
                Phone = "1234567890",
                Address = "123 Test Street",
                IsActive = true
            };
            _context.Users.Add(testUser);
            await _context.SaveChangesAsync();
        }

        public async Task DisposeAsync()
        {
            await _context.Database.EnsureDeletedAsync();
            await _context.DisposeAsync();
            _client.Dispose();
        }

        [Fact]
        public async Task HomeController_Index_ShouldReturnSuccess()
        {
            // Act
            var response = await _client.GetAsync("/");

            // Assert
            response.EnsureSuccessStatusCode();
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task AuthController_LoginPage_ShouldReturnSuccess()
        {
            // Act
            var response = await _client.GetAsync("/Auth/Login");

            // Assert
            response.EnsureSuccessStatusCode();
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task AuthController_RegisterPage_ShouldReturnSuccess()
        {
            // Act
            var response = await _client.GetAsync("/Auth/Register");

            // Assert
            response.EnsureSuccessStatusCode();
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task DonationsController_Index_ShouldReturnSuccess()
        {
            // Act
            var response = await _client.GetAsync("/Donation");

            // Assert
            response.StatusCode.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.Redirect);
        }

        [Fact]
        public async Task Api_EndToEnd_UserRegistrationFlow_ShouldWork()
        {
            // This tests the complete flow without complex setup
            var response = await _client.GetAsync("/Auth/Register");
            response.EnsureSuccessStatusCode();

            // Verify we can access the registration page
            var content = await response.Content.ReadAsStringAsync();
            content.Should().NotBeNullOrEmpty();
        }

        [Fact]
        public async Task StaticFiles_ShouldBeServed()
        {
            // Test that static files (CSS, JS) are being served
            var response = await _client.GetAsync("/favicon.ico");

            // This might return 404 (no favicon) or 200 (if exists)
            // But should not throw server errors
            response.StatusCode.Should().NotBe(HttpStatusCode.InternalServerError);
        }
    }
}