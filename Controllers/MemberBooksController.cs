// Person 4: Member-facing book browsing and book details pages.
using LibraryManagementSystem.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Controllers
{
    public class MemberBooksController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MemberBooksController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? isbn, string? availability)
        {
            var query = _context.Books
                .Include(b => b.Author)
                .Include(b => b.Genre)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(isbn))
            {
                var cleanIsbn = isbn.Trim();
                query = query.Where(b => b.ISBN.Contains(cleanIsbn));
                ViewBag.SearchIsbn = cleanIsbn;
            }

            if (availability == "available")
            {
                query = query.Where(b => b.IsAvailable);
            }
            else if (availability == "unavailable")
            {
                query = query.Where(b => !b.IsAvailable);
            }

            ViewBag.Availability = availability ?? "all";

            var books = await query
                .OrderByDescending(b => b.IsAvailable)
                .ThenBy(b => b.Title)
                .ToListAsync();

            return View(books);
        }

        public async Task<IActionResult> Details(int id)
        {
            var book = await _context.Books
                .Include(b => b.Author)
                .Include(b => b.Genre)
                .FirstOrDefaultAsync(b => b.BookId == id);

            if (book == null)
            {
                return NotFound();
            }

            return View(book);
        }
    }
}
