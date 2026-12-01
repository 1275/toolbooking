using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ToolBooking.Web.Data;
using ToolBooking.Web.Models;
using ToolBooking.Web.Services;

namespace ToolBooking.Web.Pages.Tools;

public class DetailsModel(ToolBookingContext db, TimeProvider clock) : PageModel
{
    public Tool Tool { get; private set; } = null!;
    public ToolState State { get; private set; } = null!;
    public List<Booking> Open { get; private set; } = new();
    public List<Booking> History { get; private set; } = new();
    public DateTime Now { get; private set; }
    public int TotalBookings { get; private set; }
    public double TotalHours { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var tool = await db.Tools.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id);
        if (tool is null) return NotFound();
        Tool = tool;
        Now = clock.GetLocalNow().DateTime;

        var all = await db.Bookings.AsNoTracking().Where(b => b.ToolId == id).ToListAsync();
        State = ToolState.For(tool, all, Now);
        Open = all.Where(b => b.Status == BookingStatus.Booked).OrderBy(b => b.Start).ToList();
        History = all.Where(b => b.Status != BookingStatus.Booked).OrderByDescending(b => b.Start).Take(25).ToList();

        var used = all.Where(b => b.Status != BookingStatus.Cancelled && b.Start <= Now).ToList();
        TotalBookings = used.Count;
        TotalHours = used.Sum(b => Math.Max(0, ((b.EffectiveEnd < Now ? b.EffectiveEnd : Now) - b.Start).TotalHours));
        return Page();
    }
}
