# Tool Booking

A small web site where the team books shared tools (hammer drill, chainsaw, reciprocating saw and so on) for **hours, days or weeks**.

Built with **ASP.NET Core 10 (Razor Pages)**, **Entity Framework Core** and **PostgreSQL**.

## Features

| Page | What it does |
|---|---|
| **Tools** (`/`) | All tools with live status: *Available*, *In use*, *Overdue*, *In maintenance*. Search, filter by category, "free now". |
| **Book a tool** (`/Bookings/Create`) | Pick a tool, your name, start time and a duration in hours, days or weeks. Shows when the tool is already booked. Double bookings are blocked. |
| **Schedule** (`/Schedule`) | Two-week grid, one row per tool. Click a free day to book it. |
| **Bookings** (`/Bookings`) | Open, overdue, upcoming and past bookings. Filter by person or tool. *Cancel* a booking before it starts, *Mark returned* when done (this frees the rest of the booked time). |
| **Tool page** (`/Tools/Details/{id}`) | Tool info, open bookings and history. |
| **Statistics** (`/Stats`) | For 7 / 30 / 90 / 365 days: tools in use, overdue, number of bookings, hours booked, use % per tool, top people, hours per category, bookings per month, hours vs. days vs. weeks, busiest start days. |
| **Manage tools** (`/Admin/Tools`) | Admin only. Add, edit, set to maintenance, retire (keeps history) or delete tools. |

### Booking rules

- Duration limits: 1–168 hours, 1–90 days, 1–26 weeks.
- A start time may be up to 15 minutes in the past (so "book now" works).
- Tools in *Maintenance* or *Retired* cannot be booked.
- Cancelled and returned bookings free the tool.

## Run it

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and PostgreSQL.

```bash
# 1. Start PostgreSQL (or use your own server and change the connection string)
docker compose up -d

# 2. Run the site
dotnet run --project src/ToolBooking.Web
```

Open http://localhost:5092. On first start the app creates the tables (EF Core migrations) and adds five sample tools.

## Configuration

Settings are in `src/ToolBooking.Web/appsettings.json`. Override them with environment variables in production (use `__` for `:`):

| Setting | Default | Notes |
|---|---|---|
| `ConnectionStrings__ToolBooking` | `Host=localhost;Port=5432;Database=toolbooking;Username=toolbooking;Password=toolbooking` | PostgreSQL connection string |
| `Admin__Password` | `change-me` | **Change this.** Password for *Manage tools*. |
| `Database__MigrateOnStartup` | `true` | Apply EF Core migrations on start |
| `Database__SeedSampleTools` | `true` | Add sample tools when the database is empty |

Example:

```bash
export ConnectionStrings__ToolBooking="Host=db.company.local;Database=toolbooking;Username=tb;Password=secret"
export Admin__Password="something-long"
dotnet run --project src/ToolBooking.Web
```

Times are stored as local wall-clock time (`timestamp without time zone`), so run the server in your office time zone.

## Database changes

Migrations live in `src/ToolBooking.Web/Data/Migrations`.

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/ToolBooking.Web -o Data/Migrations
```

## Tests

```bash
dotnet test
```

Tests use in-memory SQLite and a fake clock, so no database server is needed. They cover booking rules (overlap, durations, cancel/return), statistics, page loading and admin protection.

## Project layout

```
src/ToolBooking.Web/
  Models/        Tool, Booking
  Data/          DbContext, seed data, migrations
  Services/      BookingService (rules), StatsService, ToolState
  Pages/         Razor Pages (Tools, Bookings, Schedule, Stats, Admin)
tests/ToolBooking.Tests/
```

## Next steps you may want

- Sign in with company accounts (Microsoft Entra ID / Windows auth) instead of typing a name and a shared admin password.
- E-mail reminders for overdue tools.
