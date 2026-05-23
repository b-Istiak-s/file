using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Person 2: Configure user login, registration, password rules, and roles.
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.Password.RequireDigit = false;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
})
.AddRoles<IdentityRole>()
.AddDefaultTokenProviders()
.AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.HttpOnly = true;
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
EnsureBookCoverFiles(app.Environment.WebRootPath);

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Ready-to-run database setup. If the schema is missing, the demo database is recreated and seeded.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    await db.Database.EnsureCreatedAsync();

    var requiredTablesExist = await TableExistsAsync(db, "AspNetRoles")
        && await TableExistsAsync(db, "Books")
        && await ColumnExistsAsync(db, "Books", "Summary")
        && await ColumnExistsAsync(db, "BorrowRules", "RenewalLimit")
        && await ColumnExistsAsync(db, "BorrowRules", "LibraryProfileId")
        && await ColumnExistsAsync(db, "BorrowTransactions", "RenewalCount");

    if (!requiredTablesExist)
    {
        await db.Database.EnsureDeletedAsync();
        await db.Database.EnsureCreatedAsync();
    }

    await SeedRolesAndUsersAsync(userManager, roleManager);
    await SeedLibraryDataAsync(db, userManager);
}

app.Run();

static async Task SeedRolesAndUsersAsync(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
{
    foreach (var role in new[] { "Admin", "Member" })
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            await roleManager.CreateAsync(new IdentityRole(role));
        }
    }

    var admin = await EnsureUserAsync(userManager, "admin@library.com", "Library Admin", "Admin123!", "Admin");

    var members = new[]
    {
        ("amit.member@library.com", "Amit Kumar Das"),
        ("salman.member@library.com", "Salman"),
        ("juboraj.member@library.com", "Juboraj Mohaldar"),
        ("nadia.member@library.com", "Nadia Rahman"),
        ("rafi.member@library.com", "Rafi Ahmed"),
        ("sarah.member@library.com", "Sarah Khan"),
        ("john.member@library.com", "John Smith"),
        ("priya.member@library.com", "Priya Sharma")
    };

    foreach (var (email, name) in members)
    {
        await EnsureUserAsync(userManager, email, name, "123456", "Member");
    }
}

static async Task<ApplicationUser> EnsureUserAsync(UserManager<ApplicationUser> userManager, string email, string fullName, string password, string role)
{
    var user = await userManager.FindByEmailAsync(email);
    if (user == null)
    {
        user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            EmailConfirmed = true
        };
        await userManager.CreateAsync(user, password);
    }

    if (!await userManager.IsInRoleAsync(user, role))
    {
        await userManager.AddToRoleAsync(user, role);
    }

    return user;
}

static async Task SeedLibraryDataAsync(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
{
    var profile = await db.LibraryProfiles.Include(p => p.BorrowRule).FirstOrDefaultAsync();
    if (profile == null)
    {
        profile = new LibraryProfile
        {
            Name = "KOI Digital Library",
            Location = "Level 7, 11 York Street, Sydney",
            OperatingHours = "Monday to Friday: 9:00 AM - 6:00 PM; Saturday: 10:00 AM - 4:00 PM; Sunday/Public Holidays: Closed",
            ContactDetails = "library@koi.edu.au | +61 2 9283 3583"
        };
        db.LibraryProfiles.Add(profile);
        await db.SaveChangesAsync();
    }

    if (profile.BorrowRule == null && !await db.BorrowRules.AnyAsync())
    {
        db.BorrowRules.Add(new BorrowRule
        {
            MaxBooks = 5,
            LoanDays = 14,
            RenewalLimit = 1,
            FinePerDay = 2.00m,
            LibraryProfileId = profile.LibraryProfileId
        });
        await db.SaveChangesAsync();
    }

    var authorNames = new[]
    {
        "George Orwell", "Robert C. Martin", "Thomas Connolly", "Ian Griffiths", "Rui Peres",
        "Ben Frain", "Mark J. Price", "Andrew Hunt", "David Thomas", "Jon Duckett",
        "Martin Fowler", "Steve Krug"
    };
    foreach (var name in authorNames)
    {
        if (!await db.Authors.AnyAsync(a => a.Name == name))
            db.Authors.Add(new Author { Name = name });
    }
    await db.SaveChangesAsync();

    var genreNames = new[]
    {
        "Political Fiction", "Programming", "Information Technology", "Database", "Web Development",
        "Cybersecurity", "Software Engineering", "Project Management", "User Experience", "Cloud Computing"
    };
    foreach (var name in genreNames)
    {
        if (!await db.Genres.AnyAsync(g => g.Name == name))
            db.Genres.Add(new Genre { Name = name });
    }
    await db.SaveChangesAsync();

    var authors = await db.Authors.OrderBy(a => a.AuthorId).ToListAsync();
    var genres = await db.Genres.OrderBy(g => g.GenreId).ToListAsync();

    var titles = new[]
    {
        "Animal Farm", "Clean Code", "Database Systems", "Programming C#", "ASP.NET Core MVC",
        "Web Design Basics", "Secure Web Apps", "Data Modelling", "Modern JavaScript", "Cloud Web Systems",
        "Software Testing", "Human Computer Interaction", "Information Systems", "Network Security", "Agile Projects",
        "Object Oriented Design", "SQL Fundamentals", "Entity Framework Guide", "Responsive Design", "Library Systems",
        "Cybersecurity Essentials", "C# Practice Guide", "MVC Project Builder", "Data Privacy Basics", "HTML and CSS Workshop",
        "JavaScript for Beginners", "Software Requirements", "Systems Analysis", "Cloud Security", "Database Administration",
        "Web Application Security", "UX Design Notes", "Programming Logic", "Advanced Forms", "Secure Login Systems",
        "Report Writing for IT", "Borrowing System Design", "Fine Management System", "Reservation Workflow", "Book Catalogue Design",
        "Feedback Systems", "Library Reports", "Digital Library Services", "Search by ISBN", "Web Hosting Basics",
        "Debugging in Visual Studio", "GitHub for Teams", "Testing MVC Apps", "Ethical Web Development", "Accessibility in Web Design",
        "Data Annotation Basics", "Controller Actions", "Razor Views", "SQL Relationships", "Practical C# Examples",
        "Modern Web Patterns", "Library Admin Guide", "Member Portal Design", "Book Cover Management", "Security Checklist"
    };

    for (int i = 0; i < titles.Length; i++)
    {
        var isbn = $"97810000{(i + 1).ToString("D5")}";
        var existing = await db.Books.FirstOrDefaultAsync(b => b.ISBN == isbn);
        if (existing == null)
        {
            db.Books.Add(new Book
            {
                Title = titles[i],
                ISBN = isbn,
                Summary = $"{titles[i]} is part of the demo library catalogue. This summary helps members view book details before borrowing or reserving the title.",
                IsAvailable = true,
                CoverImagePath = $"/images/books/book{(i % 60) + 1}.svg",
                AuthorId = authors[i % authors.Count].AuthorId,
                GenreId = genres[i % genres.Count].GenreId
            });
        }
        else
        {
            existing.Summary ??= $"{existing.Title} is part of the demo library catalogue. This summary helps members view book details before borrowing or reserving the title.";
            existing.CoverImagePath = string.IsNullOrWhiteSpace(existing.CoverImagePath) ? $"/images/books/book{(i % 60) + 1}.svg" : existing.CoverImagePath;
        }
    }
    await db.SaveChangesAsync();

    if (!await db.BorrowTransactions.AnyAsync())
    {
        // Demo circulation data for tutor testing: returned books, active borrowed books, overdue fines, reservations, and feedback.
        var memberEmails = new[]
        {
            "amit.member@library.com", "salman.member@library.com", "juboraj.member@library.com", "nadia.member@library.com",
            "rafi.member@library.com", "sarah.member@library.com", "john.member@library.com", "priya.member@library.com"
        };
        var members = new List<ApplicationUser>();
        foreach (var email in memberEmails)
        {
            var member = await userManager.FindByEmailAsync(email);
            if (member != null) members.Add(member);
        }

        var books = await db.Books.OrderBy(b => b.BookId).Take(32).ToListAsync();
        var rule = CirculationPolicy.Normalize(await db.BorrowRules.AsNoTracking().FirstOrDefaultAsync());
        var today = DateTime.Today;

        // Returned borrowing history. These records make member history, popular books, feedback, and reports look realistic.
        for (int i = 0; i < 18 && i < books.Count; i++)
        {
            var member = members[i % members.Count];
            var borrowDate = today.AddDays(-(45 - i));
            var returnDate = borrowDate.AddDays(7 + (i % 10));
            var tx = new BorrowTransaction
            {
                BookId = books[i].BookId,
                UserId = member.Id,
                BorrowDate = borrowDate,
                DueDate = CirculationPolicy.CalculateDueDate(borrowDate, rule),
                ReturnDate = returnDate,
                IsReturned = true,
                RenewalCount = i % 6 == 0 ? 1 : 0
            };
            books[i].IsAvailable = true;
            db.BorrowTransactions.Add(tx);
            await db.SaveChangesAsync();

            var daysLate = Math.Max(0, (returnDate.Date - tx.DueDate.Date).Days);
            db.Fines.Add(new Fine
            {
                BorrowTransactionId = tx.BorrowTransactionId,
                Amount = daysLate * rule.FinePerDay,
                IsPaid = daysLate == 0 || i % 2 == 0
            });
        }

        // Active borrowed books. Some are overdue so admin reports and fines can be demonstrated.
        for (int i = 18; i < 26 && i < books.Count; i++)
        {
            var member = members[i % members.Count];
            var borrowDate = i % 2 == 0 ? today.AddDays(-20 - (i % 4)) : today.AddDays(-5 - (i % 3));
            var tx = new BorrowTransaction
            {
                BookId = books[i].BookId,
                UserId = member.Id,
                BorrowDate = borrowDate,
                DueDate = CirculationPolicy.CalculateDueDate(borrowDate, rule),
                ReturnDate = null,
                IsReturned = false,
                RenewalCount = 0
            };
            books[i].IsAvailable = false;
            db.BorrowTransactions.Add(tx);
            await db.SaveChangesAsync();

            var daysLate = Math.Max(0, (today.Date - tx.DueDate.Date).Days);
            db.Fines.Add(new Fine
            {
                BorrowTransactionId = tx.BorrowTransactionId,
                Amount = daysLate * rule.FinePerDay,
                IsPaid = daysLate == 0
            });
        }

        await db.SaveChangesAsync();

        // Reservations against currently unavailable books, so the admin Reservations page has meaningful records.
        var unavailableBooks = await db.Books.Where(b => !b.IsAvailable).OrderBy(b => b.BookId).Take(8).ToListAsync();
        for (int i = 0; i < unavailableBooks.Count; i++)
        {
            var member = members[(i + 2) % members.Count];
            if (!await db.Reservations.AnyAsync(r => r.BookId == unavailableBooks[i].BookId && r.UserId == member.Id))
            {
                db.Reservations.Add(new Reservation
                {
                    BookId = unavailableBooks[i].BookId,
                    UserId = member.Id,
                    ReservationDate = today.AddDays(-(i % 5))
                });
            }
        }

        // Extra borrow records for the first few books, so Most Popular / Trending Books have clear results.
        var popularBooks = books.Take(5).ToList();
        for (int i = 0; i < 12; i++)
        {
            var book = popularBooks[i % popularBooks.Count];
            var member = members[(i + 3) % members.Count];
            var borrowDate = today.AddDays(-80 - i);
            var returnDate = borrowDate.AddDays(8 + (i % 3));
            var tx = new BorrowTransaction
            {
                BookId = book.BookId,
                UserId = member.Id,
                BorrowDate = borrowDate,
                DueDate = CirculationPolicy.CalculateDueDate(borrowDate, rule),
                ReturnDate = returnDate,
                IsReturned = true,
                RenewalCount = 0
            };
            db.BorrowTransactions.Add(tx);
            await db.SaveChangesAsync();
            db.Fines.Add(new Fine
            {
                BorrowTransactionId = tx.BorrowTransactionId,
                Amount = 0,
                IsPaid = true
            });
        }

        var returnedTransactions = await db.BorrowTransactions
            .Where(t => t.IsReturned)
            .OrderBy(t => t.BorrowTransactionId)
            .Take(22)
            .ToListAsync();
        var demoFeedbackComments = new[]
        {
            "I borrowed this for an assignment and the examples were easy to follow. Some chapters are a bit long, but overall it helped me.",
            "The book was useful for revision. I liked the simple diagrams and the summary sections at the end of each chapter.",
            "Good book for beginners. It explains the basic ideas clearly, although a few topics could use more practical examples.",
            "I used this book while preparing my tutorial work. The content matched what we were learning in class.",
            "The writing style is clear and not too technical. I would recommend it to students who are starting this topic.",
            "It was helpful, but I had to read some parts twice. Still, the examples made the topic easier to understand.",
            "This book gave me a better idea of the subject. The case examples were the most useful part for me.",
            "A solid reference book. I did not read every chapter, but the sections I used were clear and relevant.",
            "Helpful for understanding the main concepts. I think the library should keep more copies of this title.",
            "The book was practical and easy to use for study. I found the explanations clear enough for coursework."
        };

        var demoAdminReplies = new[]
        {
            "Thank you for the feedback. We will keep this title in the recommended list.",
            "Thanks for sharing your experience. We will review whether extra copies are needed.",
            "Thank you. Your comment helps other members choose useful study resources.",
            "Thanks for the review. We are glad the book supported your coursework."
        };

        var feedbackIndex = 0;
        foreach (var tx in returnedTransactions)
        {
            if (!await db.Feedbacks.AnyAsync(f => f.BookId == tx.BookId && f.UserId == tx.UserId))
            {
                db.Feedbacks.Add(new Feedback
                {
                    BookId = tx.BookId,
                    UserId = tx.UserId,
                    Rating = 3 + (feedbackIndex % 3),
                    Comment = demoFeedbackComments[feedbackIndex % demoFeedbackComments.Length],
                    AdminReply = feedbackIndex % 3 == 0 ? demoAdminReplies[feedbackIndex % demoAdminReplies.Length] : null,
                    AdminReplyDate = feedbackIndex % 3 == 0 ? today.AddDays(-feedbackIndex) : null
                });
                feedbackIndex++;
            }
        }

        await db.SaveChangesAsync();
    }
}

static async Task<bool> TableExistsAsync(ApplicationDbContext dbContext, string tableName)
{
    var connection = dbContext.Database.GetDbConnection();
    var closeConnection = connection.State != System.Data.ConnectionState.Open;
    if (closeConnection) await connection.OpenAsync();
    try
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = @tableName";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "@tableName";
        parameter.Value = tableName;
        command.Parameters.Add(parameter);
        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result) > 0;
    }
    finally
    {
        if (closeConnection) await connection.CloseAsync();
    }
}

static async Task<bool> ColumnExistsAsync(ApplicationDbContext dbContext, string tableName, string columnName)
{
    var connection = dbContext.Database.GetDbConnection();
    var closeConnection = connection.State != System.Data.ConnectionState.Open;
    if (closeConnection) await connection.OpenAsync();
    try
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = @tableName AND COLUMN_NAME = @columnName";
        var tableParameter = command.CreateParameter();
        tableParameter.ParameterName = "@tableName";
        tableParameter.Value = tableName;
        command.Parameters.Add(tableParameter);
        var columnParameter = command.CreateParameter();
        columnParameter.ParameterName = "@columnName";
        columnParameter.Value = columnName;
        command.Parameters.Add(columnParameter);
        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result) > 0;
    }
    finally
    {
        if (closeConnection) await connection.CloseAsync();
    }
}

static void EnsureBookCoverFiles(string webRootPath)
{
    var booksFolder = Path.Combine(webRootPath, "images", "books");
    Directory.CreateDirectory(booksFolder);

    var defaultPath = Path.Combine(booksFolder, "default.svg");
    if (!File.Exists(defaultPath))
    {
        File.WriteAllText(defaultPath, """
<svg xmlns="http://www.w3.org/2000/svg" width="240" height="330" viewBox="0 0 240 330">
  <rect width="240" height="330" rx="18" fill="#dbeafe"/>
  <rect x="28" y="35" width="184" height="260" rx="10" fill="#ffffff" opacity="0.7"/>
  <text x="120" y="155" font-family="Arial, sans-serif" font-size="28" text-anchor="middle" fill="#1e3a8a" font-weight="700">Library</text>
  <text x="120" y="190" font-family="Arial, sans-serif" font-size="20" text-anchor="middle" fill="#1e40af">Book</text>
</svg>
""");
    }

    for (int i = 1; i <= 60; i++)
    {
        var coverPath = Path.Combine(booksFolder, $"book{i}.svg");
        if (File.Exists(coverPath)) continue;
        var hue = (i * 37) % 360;
        File.WriteAllText(coverPath, $"""
<svg xmlns="http://www.w3.org/2000/svg" width="240" height="330" viewBox="0 0 240 330">
  <defs>
    <linearGradient id="g" x1="0" x2="1" y1="0" y2="1">
      <stop offset="0%" stop-color="hsl({hue}, 75%, 72%)"/>
      <stop offset="100%" stop-color="hsl({(hue + 45) % 360}, 80%, 50%)"/>
    </linearGradient>
  </defs>
  <rect width="240" height="330" rx="18" fill="url(#g)"/>
  <rect x="24" y="28" width="192" height="274" rx="12" fill="rgba(255,255,255,0.28)"/>
  <text x="120" y="140" font-family="Arial, sans-serif" font-size="26" text-anchor="middle" fill="#ffffff" font-weight="700">Library</text>
  <text x="120" y="177" font-family="Arial, sans-serif" font-size="22" text-anchor="middle" fill="#ffffff">Book {i}</text>
  <text x="120" y="240" font-family="Arial, sans-serif" font-size="16" text-anchor="middle" fill="#ffffff">ICT272</text>
</svg>
""");
    }
}
