// Person 1: Database design, model classes, relationships, DbContext, and migration support.
using System.ComponentModel.DataAnnotations;

namespace LibraryManagementSystem.Models
{
    public class BorrowRule
    {
        public int BorrowRuleId { get; set; }

        [Range(1, 20, ErrorMessage = "Maximum books must be between 1 and 20.")]
        public int MaxBooks { get; set; }

        [Range(1, 90, ErrorMessage = "Loan days must be between 1 and 90.")]
        public int LoanDays { get; set; }

        [Range(0, 100, ErrorMessage = "Fine per day cannot be negative.")]
        public decimal FinePerDay { get; set; }

        [Range(0, 5, ErrorMessage = "Renewal limit must be between 0 and 5.")]
        public int RenewalLimit { get; set; } = 1;

        public int LibraryProfileId { get; set; }
        public LibraryProfile? LibraryProfile { get; set; }
    }
}
