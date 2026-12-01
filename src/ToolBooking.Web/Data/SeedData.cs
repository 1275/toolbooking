using ToolBooking.Web.Models;

namespace ToolBooking.Web.Data;

public static class SeedData
{
    /// <summary>Adds some starter tools the first time the database is created.</summary>
    public static void Initialize(ToolBookingContext db)
    {
        if (db.Tools.Any()) return;

        db.Tools.AddRange(
            new Tool { Name = "Hammer Drill", Brand = "Makita", ModelNumber = "HR2470", Category = "Drills", Location = "Workshop shelf A" },
            new Tool { Name = "Chainsaw", Brand = "Makita", ModelNumber = "DUC353Z", Category = "Saws", Location = "Garage cabinet" },
            new Tool { Name = "Reciprocating Saw", Brand = "Makita", ModelNumber = "DJR186Z", Category = "Saws", Location = "Workshop shelf B" },
            new Tool { Name = "Angle Grinder", Brand = "Makita", ModelNumber = "GA5030", Category = "Grinders", Location = "Workshop shelf B" },
            new Tool { Name = "Laser Level", Brand = "Bosch", ModelNumber = "GLL 3-80", Category = "Measuring", Location = "Office cabinet" });
        db.SaveChanges();
    }
}
