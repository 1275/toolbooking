using ToolBooking.Web.Models;
using ToolBooking.Web.Services;

namespace ToolBooking.Tests;

public class StatsServiceTests : IDisposable
{
    private readonly TestDb _t = new();
    public void Dispose() => _t.Dispose();

    private void AddBooking(int toolId, string who, DateTime start, DateTime end,
        BookingStatus status = BookingStatus.Returned, DurationUnit unit = DurationUnit.Hours)
    {
        using var db = _t.NewContext();
        db.Bookings.Add(new Booking
        {
            ToolId = toolId, BookedBy = who, Start = start, End = end, Status = status,
            DurationAmount = 1, DurationUnit = unit, CreatedAt = start,
            ReturnedAt = status == BookingStatus.Returned ? end : null
        });
        db.SaveChanges();
    }

    [Fact]
    public async Task Counts_hours_per_tool_and_person()
    {
        var drill = _t.AddTool("Hammer Drill", category: "Drills");
        var saw = _t.AddTool("Chainsaw", category: "Saws");
        var now = TestDb.Monday9;

        AddBooking(drill, "Anna", now.AddDays(-3), now.AddDays(-3).AddHours(5));
        AddBooking(drill, "anna ", now.AddDays(-2), now.AddDays(-2).AddHours(3));
        AddBooking(saw, "Ben", now.AddDays(-1), now.AddDays(-1).AddHours(10), unit: DurationUnit.Days);
        AddBooking(saw, "Ben", now.AddDays(-1), now.AddDays(-1).AddHours(10), BookingStatus.Cancelled);

        var r = await new StatsService(_t.NewContext(), _t.Clock).BuildAsync(30);

        Assert.Equal(3, r.BookingsInPeriod);
        Assert.Equal(18, r.HoursInPeriod, 3);
        Assert.Equal(8, r.Tools.Single(x => x.Tool.Id == drill).Hours, 3);
        Assert.Equal(10, r.Tools.First().Hours, 3); // sorted by hours

        var anna = Assert.Single(r.People, p => p.Name.Equals("Anna", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(2, anna.Bookings);
        Assert.Equal(10, r.HoursByCategory.Single(c => c.Label == "Saws").Value, 3);
        Assert.Equal(1, r.BookingsByUnit.Single(u => u.Label == "Days").Value);
        Assert.Equal(1, r.CancelledInPeriod);
    }

    [Fact]
    public async Task Long_booking_only_counts_hours_inside_period()
    {
        var drill = _t.AddTool();
        var now = TestDb.Monday9;
        // Started 20 days ago, still out until tomorrow.
        AddBooking(drill, "Anna", now.AddDays(-20), now.AddDays(1), BookingStatus.Booked);

        var r = await new StatsService(_t.NewContext(), _t.Clock).BuildAsync(7);

        var expected = (now - now.Date.AddDays(-6)).TotalHours;
        Assert.Equal(expected, r.HoursInPeriod, 3);
        Assert.Equal(1, r.InUseNow);
        Assert.Equal(0, r.Overdue);
    }

    [Fact]
    public async Task Detects_overdue_tools()
    {
        var drill = _t.AddTool();
        AddBooking(drill, "Anna", TestDb.Monday9.AddDays(-2), TestDb.Monday9.AddHours(-1), BookingStatus.Booked);

        var r = await new StatsService(_t.NewContext(), _t.Clock).BuildAsync(30);

        Assert.Equal(1, r.Overdue);
        Assert.Equal(1, r.InUseNow);
    }
}
