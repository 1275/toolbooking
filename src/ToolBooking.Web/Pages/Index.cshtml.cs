using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ToolBooking.Web.Data;
using ToolBooking.Web.Models;
using ToolBooking.Web.Services;

namespace ToolBooking.Web.Pages;

public class IndexModel(ToolBookingContext db, TimeProvider clock) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string? Category { get; set; }
    [BindProperty(SupportsGet = true)] public bool OnlyFree { get; set; }

    public List<(Tool Tool, ToolState State)> Items { get; private set; } = new();
    public List<string> Categories { get; private set; } = new();
    public DateTime Now { get; private set; }

    public async Task OnGetAsync()
    {
        Now = clock.GetLocalNow().DateTime;

        var tools = await db.Tools.AsNoTracking()
            .Where(t => t.Status != ToolStatus.Retired)
            .OrderBy(t => t.Category).ThenBy(t => t.Name)
            .ToListAsync();
        Categories = tools.Select(t => t.Category).Distinct().Order().ToList();

        var open = await db.Bookings.AsNoTracking()
            .Where(b => b.Status == BookingStatus.Booked)
            .ToListAsync();

        IEnumerable<Tool> filtered = tools;
        if (!string.IsNullOrWhiteSpace(Category))
            filtered = filtered.Where(t => t.Category == Category);
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var q = Q.Trim();
            filtered = filtered.Where(t =>
                new[] { t.Name, t.Brand, t.ModelNumber, t.Category, t.Location, t.SerialNumber }
                    .Any(f => f?.Contains(q, StringComparison.OrdinalIgnoreCase) == true));
        }

        Items = filtered.Select(t => (t, ToolState.For(t, open, Now)))
            .Where(x => !OnlyFree || x.Item2.Css == "status-free")
            .ToList();
    }
}
