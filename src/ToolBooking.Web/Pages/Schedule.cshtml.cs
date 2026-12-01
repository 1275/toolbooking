using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ToolBooking.Web.Data;
using ToolBooking.Web.Models;

namespace ToolBooking.Web.Pages;

/// <summary>A 14-day grid: one row per tool, one column per day.</summary>
public class ScheduleModel(ToolBookingContext db, TimeProvider clock) : PageModel
{
    public const int Days = 14;

    [BindProperty(SupportsGet = true)] public DateTime? From { get; set; }

    public DateTime Start { get; private set; }
    public DateTime Today { get; private set; }
    public List<Tool> Tools { get; private set; } = new();
    public List<Booking> Bookings { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Today = clock.GetLocalNow().DateTime.Date;
        // Start on the Monday of the selected week.
        var anchor = (From ?? Today).Date;
        Start = anchor.AddDays(-(((int)anchor.DayOfWeek + 6) % 7));
        var end = Start.AddDays(Days);

        Tools = await db.Tools.AsNoTracking()
            .Where(t => t.Status != ToolStatus.Retired)
            .OrderBy(t => t.Category).ThenBy(t => t.Name).ToListAsync();
        Bookings = await db.Bookings.AsNoTracking()
            .Where(b => b.Status != BookingStatus.Cancelled && b.Start < end && b.End > Start)
            .ToListAsync();
    }

    /// <summary>Bookings that touch the day, and how many hours of the day they cover.</summary>
    public (List<Booking> Hits, double Hours) Cell(int toolId, DateTime day)
    {
        var dayEnd = day.AddDays(1);
        var hits = Bookings.Where(b => b.ToolId == toolId && b.Start < dayEnd && b.EffectiveEnd > day).ToList();
        var hours = hits.Sum(b => ((b.EffectiveEnd < dayEnd ? b.EffectiveEnd : dayEnd) - (b.Start > day ? b.Start : day)).TotalHours);
        return (hits, Math.Min(24, hours));
    }
}
