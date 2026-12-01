using System.ComponentModel.DataAnnotations;

namespace ToolBooking.Web.Models;

public enum ToolStatus
{
    Available = 0,
    Maintenance = 1,
    Retired = 2
}

public class Tool
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(60)]
    public string? Brand { get; set; }

    [StringLength(60), Display(Name = "Model")]
    public string? ModelNumber { get; set; }

    [Required, StringLength(60)]
    public string Category { get; set; } = "General";

    [StringLength(60), Display(Name = "Serial number")]
    public string? SerialNumber { get; set; }

    [StringLength(100)]
    public string? Location { get; set; }

    [StringLength(1000), DataType(DataType.MultilineText)]
    public string? Description { get; set; }

    public ToolStatus Status { get; set; } = ToolStatus.Available;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public List<Booking> Bookings { get; set; } = new();

    public string DisplayName =>
        string.IsNullOrWhiteSpace(Brand) ? Name : $"{Brand} {Name}";
}
