using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ToolBooking.Web.Services;

namespace ToolBooking.Web.Pages;

public class StatsModel(StatsService stats) : PageModel
{
    [BindProperty(SupportsGet = true)] public int Days { get; set; } = 30;

    public StatsReport Report { get; private set; } = null!;

    public async Task OnGetAsync() => Report = await stats.BuildAsync(Days);
}
