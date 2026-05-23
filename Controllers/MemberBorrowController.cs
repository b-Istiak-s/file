// Person 4: Member borrowing page and borrow history page.
using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Controllers
{
    [Authorize]
    public class MemberBorrowController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public MemberBorrowController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var rule = CirculationPolicy.Normalize(await _context.BorrowRules.AsNoTracking().FirstOrDefaultAsync());
            var user = await _userManager.GetUserAsync(User);
            var activeBorrowCount = user == null
                ? 0
                : await _context.BorrowTransactions.CountAsync(t => t.UserId == user.Id && !t.IsReturned);

            ViewBag.AvailableBooks = await _context.Books
                .Include(b => b.Author)
                .Where(b => b.IsAvailable)
                .OrderBy(b => b.Title)
                .ToListAsync();
            ViewBag.MaxBooks = rule.MaxBooks;
            ViewBag.LoanDays = rule.LoanDays;
            ViewBag.ActiveBorrowCount = activeBorrowCount;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Request")]
        public async Task<IActionResult> BorrowRequest(int bookId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var book = await _context.Books
                .Include(b => b.Author)
                .FirstOrDefaultAsync(b => b.BookId == bookId);

            if (book == null || !book.IsAvailable)
            {
                TempData["BorrowMessage"] = "The selected book is not available.";
                return RedirectToAction("Index", "MemberBooks");
            }

            var rule = CirculationPolicy.Normalize(await _context.BorrowRules.AsNoTracking().FirstOrDefaultAsync());
            var activeBorrowCount = await _context.BorrowTransactions.CountAsync(t => t.UserId == user.Id && !t.IsReturned);
            if (activeBorrowCount >= rule.MaxBooks)
            {
                TempData["BorrowMessage"] = $"You already have {activeBorrowCount} borrowed books. The current limit is {rule.MaxBooks}.";
                return RedirectToAction(nameof(Index));
            }

            var borrowDate = DateTime.Today;
            var dueDate = CirculationPolicy.CalculateDueDate(borrowDate, rule);
            var overlappingReservations = await CirculationPolicy.GetOverlappingReservationsAsync(_context, book.BookId, borrowDate, dueDate, rule);
            var conflictingReservation = overlappingReservations
                .Where(r => r.UserId != user.Id)
                .OrderBy(r => r.ReservationDate)
                .FirstOrDefault();

            if (conflictingReservation != null)
            {
                TempData["BorrowMessage"] = $"This book is already reserved from {conflictingReservation.ReservationDate:dd MMM yyyy}.";
                return RedirectToAction("Index", "MemberBooks");
            }

            var transaction = new BorrowTransaction
            {
                BookId = book.BookId,
                UserId = user.Id,
                BorrowDate = borrowDate,
                DueDate = dueDate,
                IsReturned = false
            };

            book.IsAvailable = false;
            _context.BorrowTransactions.Add(transaction);

            var memberReservations = overlappingReservations
                .Where(r => r.UserId == user.Id)
                .ToList();

            if (memberReservations.Count > 0)
            {
                _context.Reservations.RemoveRange(memberReservations);
            }

            await _context.SaveChangesAsync();

            TempData["BorrowMessage"] = $"Book borrowed successfully. Please return it by {dueDate:dd MMM yyyy}.";
            return RedirectToAction("History");
        }

        public async Task<IActionResult> History()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var records = await _context.BorrowTransactions
                .Include(t => t.Book)
                .Include(t => t.Fine)
                .Where(t => t.UserId == user.Id)
                .OrderByDescending(t => t.BorrowDate)
                .ToListAsync();

            return View(records);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Renew(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var transaction = await _context.BorrowTransactions
                .Include(t => t.Book)
                .FirstOrDefaultAsync(t => t.BorrowTransactionId == id && t.UserId == user.Id);

            if (transaction == null || transaction.IsReturned)
            {
                TempData["BorrowMessage"] = "This borrowed book cannot be renewed.";
                return RedirectToAction(nameof(History));
            }

            var rule = CirculationPolicy.Normalize(await _context.BorrowRules.AsNoTracking().FirstOrDefaultAsync());
            if (transaction.RenewalCount >= rule.RenewalLimit)
            {
                TempData["BorrowMessage"] = $"Renewal limit reached. The current limit is {rule.RenewalLimit}.";
                return RedirectToAction(nameof(History));
            }

            var hasReservation = await _context.Reservations.AnyAsync(r => r.BookId == transaction.BookId && r.UserId != user.Id);
            if (hasReservation)
            {
                TempData["BorrowMessage"] = "This book cannot be renewed because another member has reserved it.";
                return RedirectToAction(nameof(History));
            }

            transaction.DueDate = transaction.DueDate.Date.AddDays(rule.LoanDays);
            transaction.RenewalCount += 1;
            await _context.SaveChangesAsync();

            TempData["BorrowMessage"] = $"Renewal completed. New due date is {transaction.DueDate:dd MMM yyyy}.";
            return RedirectToAction(nameof(History));
        }

    }
}
