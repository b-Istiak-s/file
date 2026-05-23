namespace LibraryManagementSystem.Models
{
    public class MemberReservationsViewModel
    {
        public int? SelectedBookId { get; set; }
        public DateTime ReservationDate { get; set; } = DateTime.Today;
        public int LoanDays { get; set; }
        public List<Book> AvailableBooks { get; set; } = new();
        public List<MemberReservationItemViewModel> Reservations { get; set; } = new();
    }

    public class MemberReservationItemViewModel
    {
        public int ReservationId { get; set; }
        public int BookId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Isbn { get; set; } = string.Empty;
        public string AuthorName { get; set; } = "Unknown";
        public DateTime ReservationDate { get; set; }
        public DateTime ReservedUntilDate { get; set; }
    }
}
