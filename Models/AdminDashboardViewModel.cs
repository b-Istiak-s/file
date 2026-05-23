namespace LibraryManagementSystem.Models
{
    public class AdminDashboardViewModel
    {
        public int TotalBooks { get; set; }
        public int AvailableBooks { get; set; }
        public int BorrowedBooks { get; set; }
        public int MemberCount { get; set; }
        public int PendingReservations { get; set; }
        public int UnpaidFines { get; set; }
        public int FeedbackCount { get; set; }
        public List<ActiveUserViewModel> MostActiveUsers { get; set; } = new();
    }

    public class ActiveUserViewModel
    {
        public string MemberId { get; set; } = string.Empty;
        public string MemberName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int BorrowCount { get; set; }
    }
}


namespace LibraryManagementSystem.Models
{
    public class BorrowTrendViewModel
    {
        public DateTime Date { get; set; }
        public int Count { get; set; }
    }
}
