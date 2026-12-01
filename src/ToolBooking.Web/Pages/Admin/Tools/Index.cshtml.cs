using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ToolBooking.Web.Data;
using ToolBooking.Web.Models;

namespace ToolBooking.Web.Pages.Admin.Tools;

public class IndexModel(ToolBookingContext db) : PageModel
{
    public List<(Tool Tool, int Bookings)> Items { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var rows = await db.Tools.AsNoTracking()
            .OrderBy(t => t.Status).ThenBy(t => t.Category).ThenBy(t => t.Name)
            .Select(t => new { Tool = t, Count = t.Bookings.Count })
            .ToListAsync();
        Items = rows.Select(r => (r.Tool, r.Count)).ToList();
    }
}
