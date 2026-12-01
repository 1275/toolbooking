using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ToolBooking.Web.Data;
using ToolBooking.Web.Models;
using ToolBooking.Web.Services;

namespace ToolBooking.Web.Pages.Bookings;

public class CreateModel(ToolBookingContext db, BookingService bookings) : PageModel
{
    public class InputModel
    {
        [Required(ErrorMessage = "Select a tool."), Display(Name = "Tool")]
        public int? ToolId { get; set; }

        [Required(ErrorMessage = "Enter your name."), StringLength(100), Display(Name = "Your name")]
        public string BookedBy { get; set; } = string.Empty;

        [Required, DataType(DataType.DateTime), Display(Name = "Start")]
        public DateTime Start { get; set; }

        [Required, Range(1, 168), Display(Name = "Duration")]
        public int Amount { get; set; } = 1;

        public DurationUnit Unit { get; set; } = DurationUnit.Days;

        [StringLength(300), Display(Name = "What is it for? (optional)")]
        public string? Purpose { get; set; }
    }

    [BindProperty] public InputModel Input { get; set; } = new();

    public List<Tool> Tools { get; private set; } = new();
    public Tool? SelectedTool { get; private set; }
    public List<Booking> SelectedToolBookings { get; private set; } = new();
    public DateTime Now { get; private set; }

    public async Task OnGetAsync(int? toolId, DateTime? start)
    {
        var now = bookings.Now;
        // Default start: now (rounded down to the quarter hour), or 07:00 on a chosen future day.
        var rounded = now.AddMinutes(-(now.Minute % 15));
        Input.Start = new DateTime(rounded.Year, rounded.Month, rounded.Day, rounded.Hour, rounded.Minute, 0);
        if (start is { } s && s >= now)
            Input.Start = s.TimeOfDay == TimeSpan.Zero ? s.Date.AddHours(7) : s;
        Input.ToolId = toolId;
        await LoadAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            await LoadAsync();
            return Page();
        }

        var result = await bookings.CreateAsync(new BookingRequest(
            Input.ToolId!.Value, Input.BookedBy, Input.Purpose, Input.Start, Input.Amount, Input.Unit));

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            await LoadAsync();
            return Page();
        }

        var b = result.Booking!;
        var tool = await db.Tools.FindAsync(b.ToolId);
        TempData["Message"] = $"Booked {tool?.DisplayName} for {b.BookedBy}: {b.Start:ddd d MMM HH:mm} – {b.End:ddd d MMM HH:mm}.";
        return RedirectToPage("/Tools/Details", new { id = b.ToolId });
    }

    private async Task LoadAsync()
    {
        Now = bookings.Now;
        Tools = await db.Tools.AsNoTracking()
            .Where(t => t.Status == ToolStatus.Available)
            .OrderBy(t => t.Category).ThenBy(t => t.Name)
            .ToListAsync();

        if (Input.ToolId is int id)
        {
            SelectedTool = await db.Tools.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id);
            SelectedToolBookings = await db.Bookings.AsNoTracking()
                .Where(b => b.ToolId == id && b.Status == BookingStatus.Booked && b.End > Now.AddDays(-1))
                .OrderBy(b => b.Start).Take(20).ToListAsync();
        }
    }
}
