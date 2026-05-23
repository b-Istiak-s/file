namespace LibraryManagementSystem.Models
{
    public class AboutPageViewModel
    {
        public LibraryProfile Profile { get; set; } = new();
        public BorrowRule BorrowRule { get; set; } = new();
        public int TotalBooks { get; set; }
        public int ActiveMembers { get; set; }
        public int ActiveBorrows { get; set; }
    }
}
