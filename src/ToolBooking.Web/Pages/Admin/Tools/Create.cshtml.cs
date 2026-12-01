using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ToolBooking.Web.Data;
using ToolBooking.Web.Models;

namespace ToolBooking.Web.Pages.Admin.Tools;

public class CreateModel(ToolBookingContext db, TimeProvider clock) : PageModel
{
    [BindProperty] public Tool Tool { get; set; } = new();

    public async Task OnGetAsync() => ViewData["Categories"] = await ToolForm.CategoriesAsync(db);

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            ViewData["Categories"] = await ToolForm.CategoriesAsync(db);
            return Page();
        }

        var tool = ToolForm.CopyTo(Tool, new Tool());
        tool.CreatedAt = clock.GetLocalNow().DateTime;
        db.Tools.Add(tool);
        await db.SaveChangesAsync();
        TempData["Message"] = $"{tool.DisplayName} added.";
        return RedirectToPage("Index");
    }
}

public static class ToolForm
{
    public static Task<List<string>> CategoriesAsync(ToolBookingContext db) =>
        db.Tools.Select(t => t.Category).Distinct().OrderBy(c => c).ToListAsync();

    /// <summary>Copy only the editable fields (never Id, CreatedAt or bookings).</summary>
    public static Tool CopyTo(Tool from, Tool to)
    {
        static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        to.Name = from.Name.Trim();
        to.Brand = Clean(from.Brand);
        to.ModelNumber = Clean(from.ModelNumber);
        to.Category = from.Category.Trim();
        to.SerialNumber = Clean(from.SerialNumber);
        to.Location = Clean(from.Location);
        to.Description = Clean(from.Description);
        to.Status = from.Status;
        return to;
    }
}
