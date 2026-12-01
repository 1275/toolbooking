using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ToolBooking.Web.Pages.Admin;

public class LoginModel(IConfiguration config) : PageModel
{
    [BindProperty] public string Password { get; set; } = string.Empty;
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }
    public string? Error { get; private set; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        var expected = config["Admin:Password"];
        if (string.IsNullOrEmpty(expected))
        {
            Error = "No admin password is set. Set Admin:Password in the configuration.";
            return Page();
        }

        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Password ?? ""), Encoding.UTF8.GetBytes(expected)))
        {
            await Task.Delay(500); // slow down guessing
            Error = "Wrong password.";
            return Page();
        }

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "admin"), new Claim(ClaimTypes.Role, "Admin")],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

        return LocalRedirect(!string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl) ? ReturnUrl : "~/Admin/Tools");
    }
}
