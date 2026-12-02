using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using CodeNect.Admin.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CodeNect.Admin.Web.Pages.Vendor;

[AllowAnonymous]
public sealed class LoginModel : PageModel
{
    private readonly VendorPortalService _portal;
    private readonly ILogger<LoginModel> _logger;

    public LoginModel(VendorPortalService portal, ILogger<LoginModel> logger)
    {
        _portal = portal;
        _logger = logger;
    }

    [BindProperty, Required, StringLength(50)] public string Username { get; set; } = "";
    [BindProperty, Required, StringLength(100)] public string Password { get; set; } = "";

    public async Task<IActionResult> OnGetAsync()
    {
        var session = await HttpContext.AuthenticateAsync(VendorPortalService.Scheme);
        return session.Succeeded ? LocalRedirect("/vendor") : Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Fail("Enter your vendor username and password.");
        try
        {
            var account = await _portal.SignInAsync(Username, Password);
            if (account is null)
                return Fail("Sign-in failed. Check your vendor credentials or contact your administrator.");

            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
                new Claim(ClaimTypes.Name, account.Name),
                new Claim(VendorPortalService.VendorCodeClaim, account.Code)
            }, VendorPortalService.Scheme);
            await HttpContext.SignInAsync(VendorPortalService.Scheme, new ClaimsPrincipal(identity));
            return LocalRedirect("/vendor");
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Vendor sign-in failed.");
            return Fail("Vendor sign-in is temporarily unavailable.");
        }
    }

    private IActionResult Fail(string message)
    {
        ModelState.AddModelError("", message);
        Password = "";
        ModelState.Remove(nameof(Password));
        return Page();
    }
}