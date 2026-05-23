// Person 1: Database design, model classes, relationships, DbContext, and migration support.
using LibraryManagementSystem.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Book> Books { get; set; }
        public DbSet<Author> Authors { get; set; }
        public DbSet<Genre> Genres { get; set; }
        public DbSet<BorrowTransaction> BorrowTransactions { get; set; }
        public DbSet<Reservation> Reservations { get; set; }
        public DbSet<Fine> Fines { get; set; }
        public DbSet<Feedback> Feedbacks { get; set; }
        public DbSet<BorrowRule> BorrowRules { get; set; }
        public DbSet<LibraryProfile> LibraryProfiles { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Book>()
                .HasIndex(b => b.ISBN)
                .IsUnique();

            builder.Entity<Book>()
                .HasOne(b => b.Author)
                .WithMany(a => a.Books)
                .HasForeignKey(b => b.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Book>()
                .HasOne(b => b.Genre)
                .WithMany(g => g.Books)
                .HasForeignKey(b => b.GenreId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<BorrowTransaction>()
                .HasOne(t => t.Book)
                .WithMany(b => b.BorrowTransactions)
                .HasForeignKey(t => t.BookId);

            builder.Entity<BorrowTransaction>()
                .HasOne(t => t.User)
                .WithMany()
                .HasForeignKey(t => t.UserId);

            builder.Entity<Fine>()
                .HasOne(f => f.BorrowTransaction)
                .WithOne(t => t.Fine)
                .HasForeignKey<Fine>(f => f.BorrowTransactionId);

            builder.Entity<Reservation>()
                .HasOne(r => r.Book)
                .WithMany(b => b.Reservations)
                .HasForeignKey(r => r.BookId);

            builder.Entity<Reservation>()
                .HasOne(r => r.User)
                .WithMany()
                .HasForeignKey(r => r.UserId);

            builder.Entity<Feedback>()
                .HasOne(f => f.Book)
                .WithMany(b => b.Feedbacks)
                .HasForeignKey(f => f.BookId);

            builder.Entity<Feedback>()
                .HasOne(f => f.User)
                .WithMany()
                .HasForeignKey(f => f.UserId);

            builder.Entity<LibraryProfile>()
                .HasOne(p => p.BorrowRule)
                .WithOne(r => r.LibraryProfile)
                .HasForeignKey<BorrowRule>(r => r.LibraryProfileId);

            builder.Entity<BorrowRule>()
                .Property(r => r.FinePerDay)
                .HasPrecision(18, 2);

            builder.Entity<Fine>()
                .Property(f => f.Amount)
                .HasPrecision(18, 2);
        }
    }
}
