using Microsoft.EntityFrameworkCore;
using ToolBooking.Web.Models;

namespace ToolBooking.Web.Data;

public class ToolBookingContext(DbContextOptions<ToolBookingContext> options) : DbContext(options)
{
    public DbSet<Tool> Tools => Set<Tool>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Tool>(e =>
        {
            e.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(t => t.Name);
            e.Ignore(t => t.DisplayName);
        });

        b.Entity<Booking>(e =>
        {
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.DurationUnit).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.Tool).WithMany(t => t.Bookings)
                .HasForeignKey(x => x.ToolId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.ToolId, x.Start, x.End });
            e.Ignore(x => x.EffectiveEnd);
            e.Ignore(x => x.Hours);
            e.Ignore(x => x.DurationText);
        });

        // The app works with local wall-clock times ("book from 08:00").
        // Store them in PostgreSQL as "timestamp without time zone".
        if (Database.IsNpgsql())
        {
            foreach (var prop in b.Model.GetEntityTypes().SelectMany(t => t.GetProperties())
                         .Where(p => p.ClrType == typeof(DateTime) || p.ClrType == typeof(DateTime?)))
            {
                prop.SetColumnType("timestamp without time zone");
            }
        }
    }
}
