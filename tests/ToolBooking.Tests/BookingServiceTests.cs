using ToolBooking.Web.Models;
using ToolBooking.Web.Services;

namespace ToolBooking.Tests;

public class BookingServiceTests : IDisposable
{
    private readonly TestDb _t = new();
    public void Dispose() => _t.Dispose();

    private BookingService Service() => new(_t.NewContext(), _t.Clock);

    private static BookingRequest Req(int toolId, DateTime start, int amount, DurationUnit unit, string who = "Anna") =>
        new(toolId, who, null, start, amount, unit);

    [Theory]
    [InlineData(3, DurationUnit.Hours, 2026, 11, 30, 12)]
    [InlineData(2, DurationUnit.Days, 2026, 12, 2, 9)]
    [InlineData(1, DurationUnit.Weeks, 2026, 12, 7, 9)]
    public void CalculateEnd_handles_hours_days_weeks(int amount, DurationUnit unit, int y, int m, int d, int h)
    {
        Assert.Equal(new DateTime(y, m, d, h, 0, 0), BookingService.CalculateEnd(TestDb.Monday9, amount, unit));
    }

    [Fact]
    public async Task Create_saves_booking_with_correct_end()
    {
        var tool = _t.AddTool();
        var r = await Service().CreateAsync(Req(tool, TestDb.Monday9.AddHours(1), 2, DurationUnit.Days));

        Assert.True(r.Success, r.Error);
        Assert.Equal(TestDb.Monday9.AddHours(1).AddDays(2), r.Booking!.End);
        using var db = _t.NewContext();
        Assert.Single(db.Bookings);
    }

    [Fact]
    public async Task Create_rejects_overlapping_booking()
    {
        var tool = _t.AddTool();
        Assert.True((await Service().CreateAsync(Req(tool, TestDb.Monday9, 1, DurationUnit.Days, "Anna"))).Success);

        var r = await Service().CreateAsync(Req(tool, TestDb.Monday9.AddHours(20), 4, DurationUnit.Hours, "Ben"));

        Assert.False(r.Success);
        Assert.Contains("Anna", r.Error);
    }

    [Fact]
    public async Task Create_allows_back_to_back_bookings()
    {
        var tool = _t.AddTool();
        Assert.True((await Service().CreateAsync(Req(tool, TestDb.Monday9, 4, DurationUnit.Hours))).Success);
        var r = await Service().CreateAsync(Req(tool, TestDb.Monday9.AddHours(4), 1, DurationUnit.Weeks, "Ben"));
        Assert.True(r.Success, r.Error);
    }

    [Fact]
    public async Task Same_time_on_different_tools_is_fine()
    {
        var drill = _t.AddTool("Hammer Drill");
        var saw = _t.AddTool("Chainsaw");
        Assert.True((await Service().CreateAsync(Req(drill, TestDb.Monday9, 1, DurationUnit.Days))).Success);
        Assert.True((await Service().CreateAsync(Req(saw, TestDb.Monday9, 1, DurationUnit.Days))).Success);
    }

    [Fact]
    public async Task Create_rejects_tool_in_maintenance()
    {
        var tool = _t.AddTool(status: ToolStatus.Maintenance);
        var r = await Service().CreateAsync(Req(tool, TestDb.Monday9.AddHours(1), 1, DurationUnit.Hours));
        Assert.False(r.Success);
    }

    [Fact]
    public async Task Create_rejects_start_in_the_past()
    {
        var tool = _t.AddTool();
        var r = await Service().CreateAsync(Req(tool, TestDb.Monday9.AddHours(-2), 1, DurationUnit.Hours));
        Assert.False(r.Success);
    }

    [Theory]
    [InlineData(0, DurationUnit.Hours)]
    [InlineData(169, DurationUnit.Hours)]
    [InlineData(91, DurationUnit.Days)]
    [InlineData(27, DurationUnit.Weeks)]
    public async Task Create_rejects_bad_duration(int amount, DurationUnit unit)
    {
        var tool = _t.AddTool();
        var r = await Service().CreateAsync(Req(tool, TestDb.Monday9.AddHours(1), amount, unit));
        Assert.False(r.Success);
    }

    [Fact]
    public async Task Cancelled_booking_frees_the_slot()
    {
        var tool = _t.AddTool();
        var first = await Service().CreateAsync(Req(tool, TestDb.Monday9.AddDays(1), 1, DurationUnit.Days));
        Assert.True((await Service().CancelAsync(first.Booking!.Id)).Success);

        var second = await Service().CreateAsync(Req(tool, TestDb.Monday9.AddDays(1), 1, DurationUnit.Days, "Ben"));
        Assert.True(second.Success, second.Error);
    }

    [Fact]
    public async Task Started_booking_cannot_be_cancelled_but_can_be_returned()
    {
        var tool = _t.AddTool();
        var b = await Service().CreateAsync(Req(tool, TestDb.Monday9, 1, DurationUnit.Weeks));
        _t.Clock.Advance(TimeSpan.FromDays(2));

        Assert.False((await Service().CancelAsync(b.Booking!.Id)).Success);

        var ret = await Service().ReturnAsync(b.Booking!.Id);
        Assert.True(ret.Success, ret.Error);
        Assert.Equal(BookingStatus.Returned, ret.Booking!.Status);
        Assert.Equal(48, ret.Booking.Hours, 3);

        // The rest of the week is free again.
        var next = await Service().CreateAsync(Req(tool, TestDb.Monday9.AddDays(2), 1, DurationUnit.Days, "Ben"));
        Assert.True(next.Success, next.Error);
    }

    [Fact]
    public async Task Upcoming_booking_cannot_be_returned()
    {
        var tool = _t.AddTool();
        var b = await Service().CreateAsync(Req(tool, TestDb.Monday9.AddDays(3), 1, DurationUnit.Days));
        Assert.False((await Service().ReturnAsync(b.Booking!.Id)).Success);
    }
}
