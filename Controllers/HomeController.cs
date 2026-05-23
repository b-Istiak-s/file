using System.Diagnostics;
using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace LibraryManagementSystem.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> logger;
        private readonly ApplicationDbContext dbContext;
        private readonly UserManager<ApplicationUser> userManager;

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext dbContext, UserManager<ApplicationUser> userManager)
        {
            this.logger = logger;
            this.dbContext = dbContext;
            this.userManager = userManager;
        }

        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var model = new HomePageViewModel
            {
                AvailableCount = await dbContext.Books.CountAsync(b => b.IsAvailable),
                TotalBooks = await dbContext.Books.CountAsync(),
                BorrowedCount = await dbContext.BorrowTransactions.CountAsync(t => !t.IsReturned)
            };

            model.NewArrivals = await dbContext.Books
                .Include(b => b.Author)
                .Include(b => b.Genre)
                .OrderByDescending(b => b.BookId)
                .Take(4)
                .ToListAsync();

            model.AvailableBooks = await dbContext.Books
                .Include(b => b.Author)
                .Where(b => b.IsAvailable)
                .OrderBy(b => b.Title)
                .Take(4)
                .ToListAsync();

            model.MostBorrowedBooks = await dbContext.BorrowTransactions
                .GroupBy(t => t.BookId)
                .Select(g => new
                {
                    BookId = g.Key,
                    BorrowCount = g.Count()
                })
                .OrderByDescending(x => x.BorrowCount)
                .ThenBy(x => x.BookId)
                .Take(5)
                .Join(
                    dbContext.Books.Include(b => b.Author),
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

            model.TrendingBooks = model.MostBorrowedBooks
                .OrderByDescending(b => b.BorrowCount)
                .ThenBy(b => b.Title)
                .Take(3)
                .ToList();

            var activeStats = await dbContext.BorrowTransactions
                .GroupBy(t => t.UserId)
                .Select(g => new { UserId = g.Key, BorrowCount = g.Count() })
                .OrderByDescending(x => x.BorrowCount)
                .Take(4)
                .ToListAsync();
            var activeUserIds = activeStats.Select(x => x.UserId).ToList();
            var activeUsers = await userManager.Users
                .Where(u => activeUserIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u);
            model.MostActiveMembers = activeStats.Select(x =>
            {
                activeUsers.TryGetValue(x.UserId, out var user);
                return new ActiveUserViewModel
                {
                    MemberId = x.UserId,
                    MemberName = user?.FullName ?? user?.Email ?? "Member",
                    Email = user?.Email ?? string.Empty,
                    BorrowCount = x.BorrowCount
                };
            }).ToList();

            model.FeedbackEntries = await
                (from feedback in dbContext.Feedbacks
                 join book in dbContext.Books on feedback.BookId equals book.BookId
                 join user in dbContext.Users on feedback.UserId equals user.Id into userJoin
                 from user in userJoin.DefaultIfEmpty()
                 orderby feedback.FeedbackId descending
                 select new PublicFeedbackViewModel
                 {
                     MemberName = user != null && !string.IsNullOrWhiteSpace(user.FullName)
                        ? user.FullName
                        : user != null
                            ? user.Email ?? "Member"
                            : "Member",
                     BookTitle = book.Title,
                     Rating = feedback.Rating,
                     Comment = feedback.Comment,
                     AdminReply = feedback.AdminReply,
                     AdminReplyDate = feedback.AdminReplyDate
                 }).ToListAsync();

            return View(model);
        }

        [AllowAnonymous]
        public IActionResult Privacy()
        {
            return View();
        }

        [AllowAnonymous]
        public async Task<IActionResult> About()
        {
            var profile = await dbContext.LibraryProfiles.FirstOrDefaultAsync();
            var rule = CirculationPolicy.Normalize(await dbContext.BorrowRules.AsNoTracking().FirstOrDefaultAsync());
            if (profile == null)
            {
                profile = new LibraryProfile
                {
                    Name = "Our Library",
                    Location = "",
                    OperatingHours = "",
                    ContactDetails = ""
                };
            }

            var memberIds = await dbContext.BorrowTransactions
                .Select(t => t.UserId)
                .Distinct()
                .ToListAsync();

            var activeMembers = await dbContext.Users.CountAsync(u => memberIds.Contains(u.Id));
            var model = new AboutPageViewModel
            {
                Profile = profile,
                BorrowRule = rule,
                TotalBooks = await dbContext.Books.CountAsync(),
                ActiveMembers = activeMembers,
                ActiveBorrows = await dbContext.BorrowTransactions.CountAsync(t => !t.IsReturned)
            };

            return View(model);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        [AllowAnonymous]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
