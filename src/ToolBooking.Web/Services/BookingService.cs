using Microsoft.EntityFrameworkCore;
using ToolBooking.Web.Data;
using ToolBooking.Web.Models;

namespace ToolBooking.Web.Services;

public record BookingRequest(
    int ToolId,
    string BookedBy,
    string? Purpose,
    DateTime Start,
    int Amount,
    DurationUnit Unit);

public record BookingResult(bool Success, string? Error, Booking? Booking)
{
    public static BookingResult Fail(string error) => new(false, error, null);
    public static BookingResult Ok(Booking b) => new(true, null, b);
}

public class BookingService(ToolBookingContext db, TimeProvider clock)
{
    /// <summary>A start time may be a little in the past, so "book now" works.</summary>
    public static readonly TimeSpan StartGrace = TimeSpan.FromMinutes(15);

    public static int MaxAmount(DurationUnit unit) => unit switch
    {
        DurationUnit.Hours => 168,
        DurationUnit.Days => 90,
        DurationUnit.Weeks => 26,
        _ => throw new ArgumentOutOfRangeException(nameof(unit))
    };

    public static DateTime CalculateEnd(DateTime start, int amount, DurationUnit unit) => unit switch
    {
        DurationUnit.Hours => start.AddHours(amount),
        DurationUnit.Days => start.AddDays(amount),
        DurationUnit.Weeks => start.AddDays(7 * amount),
        _ => throw new ArgumentOutOfRangeException(nameof(unit))
    };

    public DateTime Now => clock.GetLocalNow().DateTime;

    /// <summary>Returns the first booking for the tool that overlaps [start, end), or null.</summary>
    public Task<Booking?> FindConflictAsync(int toolId, DateTime start, DateTime end, int? ignoreBookingId = null) =>
        db.Bookings
            .Where(b => b.ToolId == toolId
                        && b.Status == BookingStatus.Booked
                        && b.Start < end && b.End > start
                        && (ignoreBookingId == null || b.Id != ignoreBookingId))
            .OrderBy(b => b.Start)
            .FirstOrDefaultAsync();

    public async Task<BookingResult> CreateAsync(BookingRequest req)
    {
        var name = req.BookedBy?.Trim();
        if (string.IsNullOrEmpty(name))
            return BookingResult.Fail("Enter your name.");

        if (req.Amount < 1 || req.Amount > MaxAmount(req.Unit))
            return BookingResult.Fail($"Duration must be 1 to {MaxAmount(req.Unit)} {req.Unit.ToString().ToLower()}.");

        var tool = await db.Tools.FindAsync(req.ToolId);
        if (tool is null)
            return BookingResult.Fail("The tool does not exist.");
        if (tool.Status != ToolStatus.Available)
            return BookingResult.Fail($"{tool.DisplayName} is not available for booking (status: {tool.Status}).");

        var start = TrimSeconds(req.Start);
        if (start < Now - StartGrace)
            return BookingResult.Fail("The start time is in the past.");

        var end = CalculateEnd(start, req.Amount, req.Unit);

        var conflict = await FindConflictAsync(tool.Id, start, end);
        if (conflict is not null)
            return BookingResult.Fail(
                $"{tool.DisplayName} is already booked by {conflict.BookedBy} from {conflict.Start:ddd d MMM HH:mm} to {conflict.End:ddd d MMM HH:mm}.");

        var booking = new Booking
        {
            ToolId = tool.Id,
            BookedBy = name,
            Purpose = string.IsNullOrWhiteSpace(req.Purpose) ? null : req.Purpose.Trim(),
            Start = start,
            End = end,
            DurationAmount = req.Amount,
            DurationUnit = req.Unit,
            Status = BookingStatus.Booked,
            CreatedAt = Now
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        return BookingResult.Ok(booking);
    }

    /// <summary>Cancel a booking that has not started yet.</summary>
    public async Task<BookingResult> CancelAsync(int bookingId)
    {
        var b = await db.Bookings.Include(x => x.Tool).FirstOrDefaultAsync(x => x.Id == bookingId);
        if (b is null) return BookingResult.Fail("The booking does not exist.");
        if (b.Status != BookingStatus.Booked) return BookingResult.Fail("Only open bookings can be cancelled.");
        if (b.Start <= Now) return BookingResult.Fail("The booking has started. Mark the tool as returned instead.");

        b.Status = BookingStatus.Cancelled;
        await db.SaveChangesAsync();
        return BookingResult.Ok(b);
    }

    /// <summary>Mark the tool as returned. This frees the tool for the rest of the booked time.</summary>
    public async Task<BookingResult> ReturnAsync(int bookingId)
    {
        var b = await db.Bookings.Include(x => x.Tool).FirstOrDefaultAsync(x => x.Id == bookingId);
        if (b is null) return BookingResult.Fail("The booking does not exist.");
        if (b.Status != BookingStatus.Booked) return BookingResult.Fail("Only open bookings can be returned.");
        if (b.Start > Now) return BookingResult.Fail("The booking has not started. Cancel it instead.");

        b.Status = BookingStatus.Returned;
        b.ReturnedAt = Now;
        await db.SaveChangesAsync();
        return BookingResult.Ok(b);
    }

    private static DateTime TrimSeconds(DateTime d) =>
        new(d.Year, d.Month, d.Day, d.Hour, d.Minute, 0, d.Kind);
}
