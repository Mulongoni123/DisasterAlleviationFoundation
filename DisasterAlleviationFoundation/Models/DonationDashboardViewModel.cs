namespace DisasterAlleviationFoundation.Models
{
    public class DonationDashboardViewModel
    {
 
    public User User { get; set; }
        public int TotalDonations { get; set; }
        public decimal TotalAmount { get; set; }
        public List<Donation> RecentDonations { get; set; }
        public List<Disaster> RecentDisasters { get; set; }
    }
}
