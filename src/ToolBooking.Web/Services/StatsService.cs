using Microsoft.EntityFrameworkCore;
using ToolBooking.Web.Data;
using ToolBooking.Web.Models;

namespace ToolBooking.Web.Services;

public record ToolStat(Tool Tool, int Bookings, double Hours, double UtilizationPercent, DateTime? LastUsed);
public record PersonStat(string Name, int Bookings, double Hours);
public record LabelValue(string Label, double Value);

public class StatsReport
{
    public int PeriodDays { get; init; }
    public DateTime From { get; init; }
    public DateTime To { get; init; }

    public int ToolCount { get; init; }
    public int AvailableToolCount { get; init; }
    public int InUseNow { get; init; }
    public int Overdue { get; init; }
    public int UpcomingBookings { get; init; }

    public int BookingsInPeriod { get; init; }
    public double HoursInPeriod { get; init; }
    public double AverageBookingHours { get; init; }
    public int CancelledInPeriod { get; init; }
    public double OverallUtilizationPercent { get; init; }

    public List<ToolStat> Tools { get; init; } = new();
    public List<PersonStat> People { get; init; } = new();
    public List<LabelValue> HoursByCategory { get; init; } = new();
    public List<LabelValue> BookingsByUnit { get; init; } = new();
    public List<LabelValue> BookingsByWeekday { get; init; } = new();
    public List<LabelValue> BookingsPerMonth { get; init; } = new();
}

public class StatsService(ToolBookingContext db, TimeProvider clock)
{
    public static readonly int[] AllowedPeriods = [7, 30, 90, 365];

    public async Task<StatsReport> BuildAsync(int periodDays)
    {
        if (!AllowedPeriods.Contains(periodDays)) periodDays = 30;

        var now = clock.GetLocalNow().DateTime;
        var from = now.Date.AddDays(-periodDays + 1);
        var to = now;
        var periodHours = (to - from).TotalHours;

        var tools = await db.Tools.AsNoTracking().OrderBy(t => t.Name).ToListAsync();
        var activeTools = tools.Where(t => t.Status != ToolStatus.Retired).ToList();

        // Bookings are few per team, so load the relevant ones and aggregate in memory.
        var yearStart = new DateTime(now.Year, now.Month, 1).AddMonths(-11);
        var loadFrom = from < yearStart ? from : yearStart;
        var bookings = await db.Bookings.AsNoTracking()
            .Where(b => b.End > loadFrom || b.Status == BookingStatus.Booked)
            .ToListAsync();

        var used = bookings.Where(b => b.Status != BookingStatus.Cancelled).ToList();
        var inPeriod = used.Where(b => b.Start < to && b.EffectiveEnd > from).ToList();

        // Hours that fall inside the period (a 2-week booking that began before the period counts partly).
        double HoursInside(Booking b)
        {
            var s = b.Start < from ? from : b.Start;
            var e = b.EffectiveEnd > to ? to : b.EffectiveEnd;
            return Math.Max(0, (e - s).TotalHours);
        }

        var toolStats = tools.Select(t =>
        {
            var mine = inPeriod.Where(b => b.ToolId == t.Id).ToList();
            var hours = mine.Sum(HoursInside);
            var lastUsed = used.Where(b => b.ToolId == t.Id && b.Start <= now)
                .Select(b => (DateTime?)b.Start).DefaultIfEmpty().Max();
            return new ToolStat(t, mine.Count, hours, periodHours > 0 ? 100 * hours / periodHours : 0, lastUsed);
        })
        .OrderByDescending(s => s.Hours).ThenBy(s => s.Tool.Name)
        .ToList();

        var totalHours = inPeriod.Sum(HoursInside);
        var capacity = periodHours * Math.Max(1, activeTools.Count);

        var catalog = tools.ToDictionary(t => t.Id);
        var months = Enumerable.Range(0, 12).Select(i => yearStart.AddMonths(i)).ToList();

        return new StatsReport
        {
            PeriodDays = periodDays,
            From = from,
            To = to,
            ToolCount = activeTools.Count,
            AvailableToolCount = activeTools.Count(t => t.Status == ToolStatus.Available),
            InUseNow = bookings.Where(b => b.IsActiveAt(now) || b.IsOverdueAt(now)).Select(b => b.ToolId).Distinct().Count(),
            Overdue = bookings.Count(b => b.IsOverdueAt(now)),
            UpcomingBookings = bookings.Count(b => b.IsUpcomingAt(now)),
            BookingsInPeriod = inPeriod.Count,
            HoursInPeriod = totalHours,
            AverageBookingHours = inPeriod.Count == 0 ? 0 : inPeriod.Average(b => b.Hours),
            CancelledInPeriod = bookings.Count(b => b.Status == BookingStatus.Cancelled && b.CreatedAt >= from),
            OverallUtilizationPercent = capacity > 0 ? 100 * totalHours / capacity : 0,
            Tools = toolStats,
            People = inPeriod
                .GroupBy(b => b.BookedBy.Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(g => new PersonStat(g.First().BookedBy.Trim(), g.Count(), g.Sum(HoursInside)))
                .OrderByDescending(p => p.Hours).Take(10).ToList(),
            HoursByCategory = inPeriod
                .Where(b => catalog.ContainsKey(b.ToolId))
                .GroupBy(b => catalog[b.ToolId].Category)
                .Select(g => new LabelValue(g.Key, g.Sum(HoursInside)))
                .OrderByDescending(x => x.Value).ToList(),
            BookingsByUnit = Enum.GetValues<DurationUnit>()
                .Select(u => new LabelValue(u.ToString(), inPeriod.Count(b => b.DurationUnit == u))).ToList(),
            BookingsByWeekday = Enumerable.Range(1, 7).Select(i => (DayOfWeek)(i % 7))
                .Select(d => new LabelValue(d.ToString()[..3], inPeriod.Count(b => b.Start.DayOfWeek == d))).ToList(),
            BookingsPerMonth = months
                .Select(m => new LabelValue(m.ToString("MMM yy"),
                    used.Count(b => b.Start >= m && b.Start < m.AddMonths(1)))).ToList()
        };
    }
}
