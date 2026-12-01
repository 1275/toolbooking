using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using ToolBooking.Web.Data;
using ToolBooking.Web.Models;

namespace ToolBooking.Tests;

/// <summary>An in-memory SQLite database and a fake clock for fast tests.</summary>
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _conn = new("DataSource=:memory:");

    public static readonly DateTime Monday9 = new(2026, 11, 30, 9, 0, 0);

    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(Monday9, TimeSpan.Zero))
    {
        // GetLocalNow() returns the wall-clock time above.
    };

    public TestDb()
    {
        Clock.SetLocalTimeZone(TimeZoneInfo.Utc);
        _conn.Open();
        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    public ToolBookingContext NewContext() =>
        new(new DbContextOptionsBuilder<ToolBookingContext>().UseSqlite(_conn).Options);

    public int AddTool(string name = "Hammer Drill", ToolStatus status = ToolStatus.Available, string category = "Drills")
    {
        using var db = NewContext();
        var t = new Tool { Name = name, Brand = "Makita", Category = category, Status = status };
        db.Tools.Add(t);
        db.SaveChanges();
        return t.Id;
    }

    public void Dispose() => _conn.Dispose();
}
