using System.ComponentModel.DataAnnotations;

namespace ToolBooking.Web.Models;

public enum DurationUnit
{
    Hours = 0,
    Days = 1,
    Weeks = 2
}

public enum BookingStatus
{
    Booked = 0,
    Returned = 1,
    Cancelled = 2
}

public class Booking
{
    public int Id { get; set; }

    public int ToolId { get; set; }
    public Tool? Tool { get; set; }

    [Required, StringLength(100), Display(Name = "Booked by")]
    public string BookedBy { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Purpose { get; set; }

    public DateTime Start { get; set; }
    public DateTime End { get; set; }

    public int DurationAmount { get; set; }
    public DurationUnit DurationUnit { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Booked;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? ReturnedAt { get; set; }

    /// <summary>The time the tool was really out: returned early ends the booking early.</summary>
    public DateTime EffectiveEnd =>
        Status == BookingStatus.Returned && ReturnedAt is { } r && r < End ? (r < Start ? Start : r) : End;

    public double Hours => (EffectiveEnd - Start).TotalHours;

    public string DurationText =>
        $"{DurationAmount} {(DurationAmount == 1 ? DurationUnit.ToString().TrimEnd('s').ToLower() : DurationUnit.ToString().ToLower())}";

    public bool IsActiveAt(DateTime now) => Status == BookingStatus.Booked && Start <= now && now < End;
    public bool IsOverdueAt(DateTime now) => Status == BookingStatus.Booked && End <= now;
    public bool IsUpcomingAt(DateTime now) => Status == BookingStatus.Booked && Start > now;
}
