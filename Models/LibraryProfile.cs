// Person 1: Database design, model classes, relationships, DbContext, and migration support.
using System.ComponentModel.DataAnnotations;

namespace LibraryManagementSystem.Models
{
    public class LibraryProfile
    {
        public int LibraryProfileId { get; set; }

        [Required(ErrorMessage = "Library name is required.")]
        [StringLength(120, ErrorMessage = "Library name cannot exceed 120 characters.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Location is required.")]
        [StringLength(200, ErrorMessage = "Location cannot exceed 200 characters.")]
        public string Location { get; set; } = string.Empty;

        [StringLength(200, ErrorMessage = "Operating hours cannot exceed 200 characters.")]
        public string? OperatingHours { get; set; }

        [StringLength(200, ErrorMessage = "Contact details cannot exceed 200 characters.")]
        public string? ContactDetails { get; set; }

        public BorrowRule? BorrowRule { get; set; }
    }
}
