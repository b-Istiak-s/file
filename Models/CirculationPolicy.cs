using LibraryManagementSystem.Data;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Models
{
    public static class CirculationPolicy
    {
        public const int DefaultMaxBooks = 5;
        public const int DefaultLoanDays = 14;
        public const decimal DefaultFinePerDay = 2.00m;
        public const int DefaultRenewalLimit = 1;

        public static BorrowRule Normalize(BorrowRule? rule)
        {
            return new BorrowRule
            {
                MaxBooks = rule?.MaxBooks > 0 ? rule.MaxBooks : DefaultMaxBooks,
                LoanDays = rule?.LoanDays > 0 ? rule.LoanDays : DefaultLoanDays,
                FinePerDay = rule?.FinePerDay >= 0 ? rule.FinePerDay : DefaultFinePerDay,
                RenewalLimit = rule?.RenewalLimit >= 0 ? rule.RenewalLimit : DefaultRenewalLimit
            };
        }

        public static DateTime CalculateDueDate(DateTime borrowDate, BorrowRule? rule)
        {
            var normalizedRule = Normalize(rule);
            return borrowDate.Date.AddDays(normalizedRule.LoanDays);
        }

        public static DateTime CalculateReservationWindowEnd(DateTime reservationDate, BorrowRule? rule)
        {
            var normalizedRule = Normalize(rule);
            return reservationDate.Date.AddDays(normalizedRule.LoanDays);
        }

        public static bool Overlaps(DateTime startA, DateTime endA, DateTime startB, DateTime endB)
        {
            return startA.Date <= endB.Date && startB.Date <= endA.Date;
        }

        public static async Task<List<Reservation>> GetOverlappingReservationsAsync(
            ApplicationDbContext context,
            int bookId,
            DateTime intervalStart,
            DateTime intervalEnd,
            BorrowRule? rule)
        {
            var reservations = await context.Reservations
                .Where(r => r.BookId == bookId && r.ReservationDate <= intervalEnd.Date)
                .ToListAsync();

            return reservations
                .Where(r => Overlaps(
                    intervalStart,
                    intervalEnd,
                    r.ReservationDate,
                    CalculateReservationWindowEnd(r.ReservationDate, rule)))
                .ToList();
        }
    }
}
