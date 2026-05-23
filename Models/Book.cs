// Person 1: Database design, model classes, relationships, DbContext, and migration support.
using System.ComponentModel.DataAnnotations;

namespace LibraryManagementSystem.Models
{
    public class Book
    {
        public int BookId { get; set; }

        [Required(ErrorMessage = "Book title is required.")]
        [StringLength(150, ErrorMessage = "Book title cannot exceed 150 characters.")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "ISBN number is required.")]
        [StringLength(20, ErrorMessage = "ISBN cannot exceed 20 characters.")]
        public string ISBN { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "Summary cannot exceed 1000 characters.")]
        public string? Summary { get; set; }

        public bool IsAvailable { get; set; }

        [StringLength(250)]
        public string? CoverImagePath { get; set; }

        [Required]
        public int AuthorId { get; set; }
        public Author? Author { get; set; }

        [Required]
        public int GenreId { get; set; }
        public Genre? Genre { get; set; }

        public ICollection<BorrowTransaction> BorrowTransactions { get; set; } = new List<BorrowTransaction>();
        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
        public ICollection<Feedback> Feedbacks { get; set; } = new List<Feedback>();
    }
}
