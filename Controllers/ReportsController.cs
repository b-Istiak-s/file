// Person 3: Admin/librarian module for managing library records and reports.
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;

namespace LibraryManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ReportsController : Controller
    {
        private readonly ApplicationDbContext dbContext;
        private readonly UserManager<ApplicationUser> userManager;

        public ReportsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            dbContext = context;
            this.userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;
            var totalBooks = await dbContext.Books.CountAsync();
            var borrowed = await dbContext.BorrowTransactions.CountAsync(b => !b.IsReturned);
            var overdue = await dbContext.BorrowTransactions.CountAsync(b => !b.IsReturned && b.DueDate < today);
            var reserved = await dbContext.Reservations.CountAsync();
            var members = (await userManager.GetUsersInRoleAsync("Member")).Count;

            var unpaidAmounts = await dbContext.Fines
                .Where(f => !f.IsPaid)
                .Select(f => f.Amount)
                .ToListAsync();

            ViewBag.TotalBooks = totalBooks;
            ViewBag.AvailableBooks = await dbContext.Books.CountAsync(b => b.IsAvailable);
            ViewBag.Borrowed = borrowed;
            ViewBag.Overdue = overdue;
            ViewBag.Reserved = reserved;
            ViewBag.MemberCount = members;
            ViewBag.UnpaidFines = unpaidAmounts.Any() ? unpaidAmounts.Sum() : 0m;

            ViewBag.MostPopularBooks = await dbContext.BorrowTransactions
                .GroupBy(t => t.BookId)
                .Select(g => new { BookId = g.Key, BorrowCount = g.Count() })
                .OrderByDescending(x => x.BorrowCount)
                .Take(5)
                .Join(dbContext.Books.Include(b => b.Author),
                    stats => stats.BookId,
                    book => book.BookId,
                    (stats, book) => new PopularBookViewModel
                    {
                        BookId = book.BookId,
                        Title = book.Title,
                        AuthorName = book.Author != null ? book.Author.Name : "Unknown",
                        Isbn = book.ISBN,
                        CoverImagePath = book.CoverImagePath,
                        BorrowCount = stats.BorrowCount
                    })
                .ToListAsync();

            var activeStats = await dbContext.BorrowTransactions
                .GroupBy(t => t.UserId)
                .Select(g => new { UserId = g.Key, BorrowCount = g.Count() })
                .OrderByDescending(x => x.BorrowCount)
                .Take(5)
                .ToListAsync();
            var userIds = activeStats.Select(x => x.UserId).ToList();
            var userLookup = await userManager.Users
                .Where(u => userIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u);
            ViewBag.MostActiveMembers = activeStats.Select(x =>
            {
                userLookup.TryGetValue(x.UserId, out var user);
                return new ActiveUserViewModel
                {
                    MemberId = x.UserId,
                    MemberName = user?.FullName ?? user?.Email ?? x.UserId,
                    Email = user?.Email ?? string.Empty,
                    BorrowCount = x.BorrowCount
                };
            }).ToList();

            ViewBag.BorrowingTrends = await dbContext.BorrowTransactions
                .GroupBy(t => t.BorrowDate.Date)
                .Select(g => new BorrowTrendViewModel { Date = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Date)
                .Take(7)
                .OrderBy(x => x.Date)
                .ToListAsync();

            ViewBag.OverdueBooks = await dbContext.BorrowTransactions
                .Include(t => t.Book)
                .Where(t => !t.IsReturned && t.DueDate < today)
                .OrderBy(t => t.DueDate)
                .Take(10)
                .ToListAsync();

            return View();
        }
    }
}
