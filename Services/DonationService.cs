using Microsoft.EntityFrameworkCore;
using DisasterAlleviationFoundation.Data;
using DisasterAlleviationFoundation.Models;

namespace DisasterAlleviationFoundation.Services
{
    public class DonationService : IDonationService
    {
        private readonly ApplicationDbContext _context;

        public DonationService(ApplicationDbContext context)
        {
            _context = context;
        }

        public bool AddDonation(Donation donation)
        {
            try
            {
                // Validate required fields
                if (donation == null ||
                    string.IsNullOrEmpty(donation.DonationType) ||
                    string.IsNullOrEmpty(donation.Category) ||
                    string.IsNullOrEmpty(donation.Description) ||
                    string.IsNullOrEmpty(donation.PreferredLocation) ||
                    string.IsNullOrEmpty(donation.SpecialInstructions) ||
                    string.IsNullOrEmpty(donation.Unit) ||
                    donation.UserId <= 0)
                {
                    return false;
                }

                // Validate amount for monetary donations
                if (donation.DonationType == "Money" && donation.Amount <= 0)
                {
                    return false;
                }

                // Validate user exists
                var userExists = _context.Users.Any(u => u.Id == donation.UserId);
                if (!userExists)
                {
                    return false;
                }

                // Validate date (cannot be future date)
                if (donation.DonatedAt > DateTime.UtcNow)
                {
                    return false;
                }

                // Set default values if not provided
                if (donation.DonatedAt == default)
                {
                    donation.DonatedAt = DateTime.UtcNow;
                }

                if (string.IsNullOrEmpty(donation.Status))
                {
                    donation.Status = "Pending";
                }

                donation.CreatedAt = DateTime.UtcNow;

                _context.Donations.Add(donation);
                _context.SaveChanges();

                return true;
            }
            catch (Exception ex)
            {
                // Log the exception for debugging
                Console.WriteLine($"Donation service error: {ex.Message}");
                return false;
            }
        }

        public decimal CalculateTotalDonations()
        {
            return _context.Donations
                .Where(d => d.DonationType == "Money" && d.Amount > 0)
                .Sum(d => d.Amount);
        }

        public int GetTotalDonationCount()
        {
            return _context.Donations.Count();
        }

        public List<Donation> GetRecentDonations(int days)
        {
            var cutoffDate = DateTime.UtcNow.AddDays(-days);
            return _context.Donations
                .Include(d => d.User)
                .Where(d => d.DonatedAt >= cutoffDate)
                .OrderByDescending(d => d.DonatedAt)
                .ToList();
        }

        public List<CategoryDonationSummary> GetDonationsByCategory()
        {
            return _context.Donations
                .Where(d => d.DonationType == "Money" && d.Amount > 0)
                .GroupBy(d => d.Category)
                .Select(g => new CategoryDonationSummary
                {
                    CategoryName = g.Key,
                    TotalAmount = g.Sum(d => d.Amount),
                    DonationCount = g.Count()
                })
                .ToList();
        }

        public List<Donation> GetDonationsByUser(int userId)
        {
            return _context.Donations
                .Where(d => d.UserId == userId)
                .OrderByDescending(d => d.DonatedAt)
                .ToList();
        }
    }
}