using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ToolBooking.Web.Data;
using ToolBooking.Web.Models;
using ToolBooking.Web.Services;

namespace ToolBooking.Web.Pages.Bookings;

public class IndexModel(ToolBookingContext db, BookingService bookings) : PageModel
{
    public static readonly string[] Views = ["current", "overdue", "upcoming", "past", "all"];

    [BindProperty(SupportsGet = true)] public string View { get; set; } = "current";
    [BindProperty(SupportsGet = true)] public string? Person { get; set; }
    [BindProperty(SupportsGet = true)] public int? ToolId { get; set; }

    public List<Booking> Items { get; private set; } = new();
    public List<Tool> Tools { get; private set; } = new();
    public DateTime Now { get; private set; }

    public async Task OnGetAsync()
    {
        Now = bookings.Now;
        if (!Views.Contains(View)) View = "current";

        Tools = await db.Tools.AsNoTracking().OrderBy(t => t.Name).ToListAsync();

        var q = db.Bookings.AsNoTracking().Include(b => b.Tool).AsQueryable();
        if (ToolId is int tid) q = q.Where(b => b.ToolId == tid);
        if (!string.IsNullOrWhiteSpace(Person))
        {
            var p = Person.Trim().ToLower();
            q = q.Where(b => b.BookedBy.ToLower().Contains(p));
        }

        var now = Now;
        q = View switch
        {
            // "Current" = everything still open: in use, overdue and upcoming.
            "current" => q.Where(b => b.Status == BookingStatus.Booked),
            "overdue" => q.Where(b => b.Status == BookingStatus.Booked && b.End <= now),
            "upcoming" => q.Where(b => b.Status == BookingStatus.Booked && b.Start > now),
            "past" => q.Where(b => b.Status != BookingStatus.Booked),
            _ => q
        };

        q = View is "past" or "all"
            ? q.OrderByDescending(b => b.Start)
            : q.OrderBy(b => b.Start);

        Items = await q.Take(500).ToListAsync();
    }

    public async Task<IActionResult> OnPostCancelAsync(int id, string? returnUrl)
    {
        var r = await bookings.CancelAsync(id);
        TempData[r.Success ? "Message" : "Error"] = r.Success
            ? $"Booking for {r.Booking!.Tool?.DisplayName} cancelled."
            : r.Error;
        return LocalRedirect(SafeReturn(returnUrl));
    }

    public async Task<IActionResult> OnPostReturnAsync(int id, string? returnUrl)
    {
        var r = await bookings.ReturnAsync(id);
        TempData[r.Success ? "Message" : "Error"] = r.Success
            ? $"{r.Booking!.Tool?.DisplayName} marked as returned. Thank you!"
            : r.Error;
        return LocalRedirect(SafeReturn(returnUrl));
    }

    private string SafeReturn(string? url) =>
        !string.IsNullOrEmpty(url) && Url.IsLocalUrl(url) ? url : Url.Page("/Bookings/Index")!;
}
