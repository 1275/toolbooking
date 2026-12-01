using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using ToolBooking.Web.Models;
using ToolBooking.Web.Services;

namespace ToolBooking.Tests;

/// <summary>The app under a sub-folder, like an IIS application at /toolbooking.</summary>
public class SubPathFactory : AppFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureServices(s => s.AddTransient<IStartupFilter, PathBaseFilter>());
    }

    private sealed class PathBaseFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) =>
            app => { app.UsePathBase("/toolbooking"); next(app); };
    }
}

public class SubPathTests(SubPathFactory factory) : IClassFixture<SubPathFactory>
{
    [Fact]
    public async Task Links_and_return_urls_keep_the_sub_folder()
    {
        var html = await factory.CreateClient().GetStringAsync("/toolbooking/Tools/Details/1");
        Assert.Contains("href=\"/toolbooking/Bookings/Create?toolId=1\"", html);
        Assert.Contains("href=\"/toolbooking/css/site", html);

        using (var scope = factory.Services.CreateScope())
        {
            var svc = scope.ServiceProvider.GetRequiredService<BookingService>();
            var r = await svc.CreateAsync(new BookingRequest(1, "Anna", null, svc.Now.AddDays(1), 1, DurationUnit.Days));
            Assert.True(r.Success, r.Error);
        }

        var details = await factory.CreateClient().GetStringAsync("/toolbooking/Tools/Details/1");
        Assert.Contains("returnUrl=%2Ftoolbooking%2FTools%2FDetails%2F1", details);

        var list = await factory.CreateClient().GetStringAsync("/toolbooking/Bookings?view=all");
        Assert.Contains("returnUrl=%2Ftoolbooking%2FBookings%3Fview%3Dall", list);
    }

    [Fact]
    public async Task Admin_login_redirect_keeps_the_sub_folder()
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var res = await client.GetAsync("/toolbooking/Admin/Tools");
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.StartsWith("http://localhost/toolbooking/Admin/Login", res.Headers.Location!.ToString());
    }
}
