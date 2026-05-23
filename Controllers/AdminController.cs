// Person 3: Admin/librarian module for managing library records and reports.
using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext dbContext;
        private readonly UserManager<ApplicationUser> userManager;

        public AdminController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            dbContext = context;
            this.userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var model = new AdminDashboardViewModel
            {
                TotalBooks = await dbContext.Books.CountAsync(),
                AvailableBooks = await dbContext.Books.CountAsync(b => b.IsAvailable),
                BorrowedBooks = await dbContext.BorrowTransactions.CountAsync(b => !b.IsReturned),
                MemberCount = (await userManager.GetUsersInRoleAsync("Member")).Count,
                PendingReservations = await dbContext.Reservations.CountAsync(),
                UnpaidFines = await dbContext.Fines.CountAsync(f => !f.IsPaid),
                FeedbackCount = await dbContext.Feedbacks.CountAsync()
            };

            model.MostActiveUsers = await dbContext.BorrowTransactions
                .GroupBy(t => t.UserId)
                .Select(g => new
                {
                    UserId = g.Key,
                    BorrowCount = g.Count()
                })
                .OrderByDescending(x => x.BorrowCount)
                .ThenBy(x => x.UserId)
                .Take(5)
                .Join(
                    userManager.Users,
                    stats => stats.UserId,
                    user => user.Id,
                    (stats, user) => new ActiveUserViewModel
                    {
                        MemberId = user.Id,
                        MemberName = !string.IsNullOrWhiteSpace(user.FullName) ? user.FullName : user.Email ?? user.Id,
                        Email = user.Email ?? string.Empty,
                        BorrowCount = stats.BorrowCount
                    })
                .ToListAsync();

            return View(model);
        }
    }
}
