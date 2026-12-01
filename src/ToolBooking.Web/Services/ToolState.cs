using ToolBooking.Web.Models;

namespace ToolBooking.Web.Services;

/// <summary>What a tool is doing right now, for display.</summary>
public record ToolState(string Css, string Text, Booking? Current, Booking? Next)
{
    public bool CanBook(Tool t) => t.Status == ToolStatus.Available;

    public static ToolState For(Tool tool, IEnumerable<Booking> bookings, DateTime now)
    {
        var open = bookings.Where(b => b.ToolId == tool.Id && b.Status == BookingStatus.Booked)
            .OrderBy(b => b.Start).ToList();
        var overdue = open.FirstOrDefault(b => b.IsOverdueAt(now));
        var current = open.FirstOrDefault(b => b.IsActiveAt(now));
        var next = open.FirstOrDefault(b => b.IsUpcomingAt(now));

        if (tool.Status == ToolStatus.Retired) return new("status-off", "Retired", null, null);
        if (tool.Status == ToolStatus.Maintenance) return new("status-off", "In maintenance", current ?? overdue, next);
        if (overdue is not null) return new("status-late", "Overdue", overdue, next);
        if (current is not null) return new("status-busy", "In use", current, next);
        return new("status-free", "Available", null, next);
    }
}
