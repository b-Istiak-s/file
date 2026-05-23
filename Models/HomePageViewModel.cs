namespace LibraryManagementSystem.Models
{
    public class HomePageViewModel
    {
        public int AvailableCount { get; set; }
        public int TotalBooks { get; set; }
        public int BorrowedCount { get; set; }
        public List<Book> NewArrivals { get; set; } = new();
        public List<Book> AvailableBooks { get; set; } = new();
        public List<PopularBookViewModel> MostBorrowedBooks { get; set; } = new();
        public List<PopularBookViewModel> TrendingBooks { get; set; } = new();
        public List<ActiveUserViewModel> MostActiveMembers { get; set; } = new();
        public List<PublicFeedbackViewModel> FeedbackEntries { get; set; } = new();
    }

    public class PopularBookViewModel
    {
        public int BookId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string AuthorName { get; set; } = "Unknown";
        public string Isbn { get; set; } = string.Empty;
        public string? CoverImagePath { get; set; }
        public int BorrowCount { get; set; }
    }

    public class PublicFeedbackViewModel
    {
        public string MemberName { get; set; } = "Anonymous Member";
        public string BookTitle { get; set; } = string.Empty;
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public string? AdminReply { get; set; }
        public DateTime? AdminReplyDate { get; set; }
    }
}
