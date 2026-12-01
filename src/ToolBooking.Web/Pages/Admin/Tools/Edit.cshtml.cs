using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ToolBooking.Web.Data;
using ToolBooking.Web.Models;

namespace ToolBooking.Web.Pages.Admin.Tools;

public class EditModel(ToolBookingContext db, TimeProvider clock) : PageModel
{
    [BindProperty] public Tool Tool { get; set; } = new();
    public int OpenBookings { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var tool = await db.Tools.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id);
        if (tool is null) return NotFound();
        Tool = tool;
        await LoadAsync(id);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var tool = await db.Tools.FirstOrDefaultAsync(t => t.Id == id);
        if (tool is null) return NotFound();

        if (!ModelState.IsValid)
        {
            Tool.Id = id;
            await LoadAsync(id);
            return Page();
        }

        ToolForm.CopyTo(Tool, tool);
        await db.SaveChangesAsync();
        TempData["Message"] = $"{tool.DisplayName} saved.";
        return RedirectToPage("Index");
    }

    private async Task LoadAsync(int id)
    {
        var now = clock.GetLocalNow().DateTime;
        ViewData["Categories"] = await ToolForm.CategoriesAsync(db);
        OpenBookings = await db.Bookings.CountAsync(b => b.ToolId == id && b.Status == BookingStatus.Booked && b.End > now);
    }
}
