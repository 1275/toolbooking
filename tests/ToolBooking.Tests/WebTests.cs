using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ToolBooking.Web.Data;

namespace ToolBooking.Tests;

/// <summary>Runs the real web app on an in-memory SQLite database.</summary>
public class AppFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _conn = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _conn.Open();
        builder.UseSetting("Database:MigrateOnStartup", "false");
        builder.UseSetting("Admin:Password", "test-pass");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ToolBookingContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ToolBookingContext>>();
            services.AddDbContext<ToolBookingContext>(o => o.UseSqlite(_conn));

            using var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ToolBookingContext>();
            db.Database.EnsureCreated();
            SeedData.Initialize(db);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _conn.Dispose();
    }
}

public class WebTests(AppFactory factory) : IClassFixture<AppFactory>
{
    [Theory]
    [InlineData("/")]
    [InlineData("/Schedule")]
    [InlineData("/Bookings")]
    [InlineData("/Bookings/Create")]
    [InlineData("/Bookings/Create?toolId=1")]
    [InlineData("/Stats")]
    [InlineData("/Stats?days=365")]
    [InlineData("/Tools/Details/1")]
    [InlineData("/Admin/Login")]
    public async Task Public_pages_load(string url)
    {
        var res = await factory.CreateClient().GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task Home_lists_seeded_makita_tools()
    {
        var html = await factory.CreateClient().GetStringAsync("/");
        Assert.Contains("Makita Hammer Drill", html);
        Assert.Contains("Makita Chainsaw", html);
        Assert.Contains("Makita Reciprocating Saw", html);
    }

    [Theory]
    [InlineData("/Admin/Tools")]
    [InlineData("/Admin/Tools/Create")]
    [InlineData("/Admin/Tools/Edit/1")]
    public async Task Admin_pages_need_login(string url)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var res = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.Contains("/Admin/Login", res.Headers.Location!.ToString());
    }
}
