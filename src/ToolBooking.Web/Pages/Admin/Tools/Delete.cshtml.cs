using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ToolBooking.Web.Data;
using ToolBooking.Web.Models;

namespace ToolBooking.Web.Pages.Admin.Tools;

public class DeleteModel(ToolBookingContext db) : PageModel
{
    public Tool Tool { get; private set; } = null!;
    public int BookingCount { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var tool = await db.Tools.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id);
        if (tool is null) return NotFound();
        Tool = tool;
        BookingCount = await db.Bookings.CountAsync(b => b.ToolId == id);
        return Page();
    }

    /// <summary>Keep the tool and its history, but hide it and stop new bookings.</summary>
    public async Task<IActionResult> OnPostRetireAsync(int id)
    {
        var tool = await db.Tools.FindAsync(id);
        if (tool is null) return NotFound();
        tool.Status = ToolStatus.Retired;
        await db.SaveChangesAsync();
        TempData["Message"] = $"{tool.DisplayName} retired. Its history is kept for statistics.";
        return RedirectToPage("Index");
    }

    /// <summary>Delete the tool and all its bookings for good.</summary>
    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var tool = await db.Tools.FindAsync(id);
        if (tool is null) return NotFound();
        db.Tools.Remove(tool);
        await db.SaveChangesAsync();
        TempData["Message"] = $"{tool.DisplayName} deleted.";
        return RedirectToPage("Index");
    }
}
