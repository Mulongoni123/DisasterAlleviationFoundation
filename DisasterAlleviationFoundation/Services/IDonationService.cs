using DisasterAlleviationFoundation.Models;

namespace DisasterAlleviationFoundation.Services
{
    public interface IDonationService
    {
        bool AddDonation(Donation donation);
        decimal CalculateTotalDonations();
        int GetTotalDonationCount();
        List<Donation> GetRecentDonations(int days);
        List<CategoryDonationSummary> GetDonationsByCategory();
        List<Donation> GetDonationsByUser(int userId);
    }

    public class CategoryDonationSummary
    {
        public string CategoryName { get; set; }
        public decimal TotalAmount { get; set; }
        public int DonationCount { get; set; }
    }
}