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
# 1. Start PostgreSQL: your own server, or `docker compose up -d` for a test database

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

## Deploy to IIS (Windows)

1. On the server, install the **ASP.NET Core 10 Hosting Bundle** (from the .NET 10 download page). Then restart IIS: `net stop was /y` and `net start w3svc`.
2. Publish the app:
   ```powershell
   dotnet publish src/ToolBooking.Web -c Release -o C:\inetpub\toolbooking
   ```
   This makes the `web.config` for IIS (in-process hosting).
3. In IIS Manager, add an app pool `ToolBooking`:
   - .NET CLR version: **No Managed Code**
   - Advanced settings → **Load User Profile: True** (keeps the admin login keys after a restart)
4. Add a site (or an application under an existing site, for example `/toolbooking`) that points to `C:\inetpub\toolbooking` and uses the `ToolBooking` app pool. Add an **https** binding with your company certificate.
5. Put the settings on the **app pool**, not in `web.config` or `appsettings.json` (a new publish overwrites those files):
   ```powershell
   $appcmd = "$env:windir\system32\inetsrv\appcmd.exe"
   & $appcmd set config -section:system.applicationHost/applicationPools /+"[name='ToolBooking'].environmentVariables.[name='ConnectionStrings__ToolBooking',value='Host=dbserver;Database=toolbooking;Username=toolbooking;Password=SECRET']" /commit:apphost
   & $appcmd set config -section:system.applicationHost/applicationPools /+"[name='ToolBooking'].environmentVariables.[name='Admin__Password',value='SECRET']" /commit:apphost
   ```
6. Open the site. On the first start the app creates the tables.

To update: stop the app pool (or put an `app_offline.htm` file in the folder), publish again, start the app pool.

If the site does not start (HTTP 500.30), set `stdoutLogEnabled="true"` in `web.config`, make a `logs` folder that the app pool can write to, and read the log.

## PostgreSQL without Docker

```sql
CREATE USER toolbooking WITH PASSWORD 'long-secret-password';
CREATE DATABASE toolbooking OWNER toolbooking;
```

The app user must own the database, because the app creates its tables on start. If your DBA must run the changes, set `Database__MigrateOnStartup=false` and give the DBA this script:

```bash
dotnet tool restore
dotnet ef migrations script --idempotent --project src/ToolBooking.Web -o toolbooking.sql
```

Make a backup every day, for example `pg_dump -Fc -U toolbooking toolbooking > toolbooking.dump`, and test a restore one time.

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
