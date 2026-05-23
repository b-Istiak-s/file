// Person 3: Admin/librarian module for managing library records and reports.
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using System;
using Microsoft.AspNetCore.Identity;
using System.Linq;

namespace LibraryManagementSystem.Controllers
{
    [Authorize]
    public class ReservationController : Controller
    {
        private readonly ApplicationDbContext dbContext;
        private readonly UserManager<ApplicationUser> userManager;

        public ReservationController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            dbContext = context;
            this.userManager = userManager;
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Index()
        {
            var list = await dbContext.Reservations
                .Include(r => r.Book)
                    .ThenInclude(b => b!.Author)
                .Include(r => r.Book)
                    .ThenInclude(b => b!.Genre)
                .OrderByDescending(r => r.ReservationDate)
                .ToListAsync();
            return View(list);
        }

        public async Task<IActionResult> MyReservations(int? bookId)
        {
            var user = await userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var rule = CirculationPolicy.Normalize(await dbContext.BorrowRules.AsNoTracking().FirstOrDefaultAsync());
            var availableBooks = await dbContext.Books
                .Include(b => b.Author)
                .Include(b => b.Genre)
                .OrderByDescending(b => !b.IsAvailable)
                .ThenBy(b => b.Title)
                .ToListAsync();

            var reservations = await dbContext.Reservations
                .Where(r => r.UserId == user.Id)
                .Include(r => r.Book)
                    .ThenInclude(b => b!.Author)
                .OrderByDescending(r => r.ReservationDate)
                .ToListAsync();

            var model = new MemberReservationsViewModel
            {
                SelectedBookId = availableBooks.Any(b => b.BookId == bookId) ? bookId : null,
                LoanDays = rule.LoanDays,
                AvailableBooks = availableBooks,
                Reservations = reservations.Select(r => new MemberReservationItemViewModel
                {
                    ReservationId = r.ReservationId,
                    BookId = r.BookId,
                    Title = r.Book?.Title ?? "Unknown",
                    Isbn = r.Book?.ISBN ?? "-",
                    AuthorName = r.Book?.Author?.Name ?? "Unknown",
                    ReservationDate = r.ReservationDate,
                    ReservedUntilDate = CirculationPolicy.CalculateReservationWindowEnd(r.ReservationDate, rule)
                }).ToList()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(int bookId, string userName, DateTime? reservationDate)
        {
            var book = await dbContext.Books.FindAsync(bookId);
            if (book == null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(userName))
            {
                TempData["ReservationError"] = "User name is required.";
                return RedirectToAction("Index", "Books");
            }

            var member = await userManager.Users.FirstOrDefaultAsync(u => u.Id == userName.Trim() || u.Email == userName.Trim());
            if (member == null || !await userManager.IsInRoleAsync(member, "Member"))
            {
                TempData["ReservationError"] = "Please select a valid member.";
                return RedirectToAction("Index", "Books");
            }

            var reservationStart = reservationDate?.Date ?? DateTime.Today;
            if (reservationStart < DateTime.Today)
            {
                TempData["ReservationError"] = "Reservation date cannot be in the past.";
                return RedirectToAction("Index", "Books");
            }

            var rule = CirculationPolicy.Normalize(await dbContext.BorrowRules.AsNoTracking().FirstOrDefaultAsync());
            var conflictingReservation = await GetConflictingReservationAsync(bookId, reservationStart, rule);
            if (conflictingReservation != null)
            {
                TempData["ReservationError"] = $"This book is already reserved from {conflictingReservation.ReservationDate:dd MMM yyyy}.";
                return RedirectToAction("Index", "Books");
            }

            var reservation = new Reservation
            {
                BookId = bookId,
                UserId = member.Id,
                ReservationDate = reservationStart
            };

            dbContext.Reservations.Add(reservation);
            await dbContext.SaveChangesAsync();

            return RedirectToAction("Index", "Books");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateForMember(int bookId, DateTime? reservationDate)
        {
            var user = await userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var book = await dbContext.Books.FindAsync(bookId);
            if (book == null)
            {
                TempData["ReservationMessage"] = "The selected book could not be found.";
                return RedirectToAction(nameof(MyReservations));
            }

            if (book.IsAvailable)
            {
                TempData["ReservationMessage"] = "This book is available now. You can borrow it instead of reserving it.";
                return RedirectToAction("Details", "MemberBooks", new { id = bookId });
            }

            var alreadyReserved = await dbContext.Reservations.AnyAsync(r => r.BookId == bookId && r.UserId == user.Id);
            if (alreadyReserved)
            {
                TempData["ReservationMessage"] = "You have already reserved this book.";
                return RedirectToAction("Index", "MemberBooks");
            }

            var reservationStart = reservationDate?.Date ?? DateTime.Today;
            if (reservationStart < DateTime.Today)
            {
                TempData["ReservationMessage"] = "Reservation date cannot be in the past.";
                return RedirectToAction(nameof(MyReservations), new { bookId });
            }

            var rule = CirculationPolicy.Normalize(await dbContext.BorrowRules.AsNoTracking().FirstOrDefaultAsync());
            var conflictingReservation = await GetConflictingReservationAsync(bookId, reservationStart, rule);
            if (conflictingReservation != null)
            {
                TempData["ReservationMessage"] = $"This book is already reserved from {conflictingReservation.ReservationDate:dd MMM yyyy}.";
                return RedirectToAction(nameof(MyReservations), new { bookId });
            }

            dbContext.Reservations.Add(new Reservation
            {
                BookId = bookId,
                UserId = user.Id,
                ReservationDate = reservationStart
            });

            await dbContext.SaveChangesAsync();
            TempData["ReservationMessage"] = $"Reservation saved for {book.Title}.";
            return RedirectToAction("Index", "MemberBooks");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var res = await dbContext.Reservations.FindAsync(id);
            if (res == null)
            {
                return RedirectToAction(User.IsInRole("Admin") ? nameof(Index) : nameof(MyReservations));
            }

            var user = await userManager.GetUserAsync(User);
            var isAdmin = User.IsInRole("Admin");
            if (!isAdmin && (user == null || res.UserId != user.Id))
            {
                return Forbid();
            }

            dbContext.Reservations.Remove(res);
            await dbContext.SaveChangesAsync();

            if (isAdmin)
            {
                return RedirectToAction(nameof(Index));
            }

            TempData["ReservationMessage"] = "Reservation cancelled.";
            return RedirectToAction(nameof(MyReservations));
        }

        private async Task<Reservation?> GetConflictingReservationAsync(int bookId, DateTime reservationStart, BorrowRule rule)
        {
            var reservationEnd = CirculationPolicy.CalculateReservationWindowEnd(reservationStart, rule);
            var overlappingReservations = await CirculationPolicy.GetOverlappingReservationsAsync(
                dbContext,
                bookId,
                reservationStart,
                reservationEnd,
                rule);

            return overlappingReservations
                .OrderBy(r => r.ReservationDate)
                .FirstOrDefault();
        }
    }
}
