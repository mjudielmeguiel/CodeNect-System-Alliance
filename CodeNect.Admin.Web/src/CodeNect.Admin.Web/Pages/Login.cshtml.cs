using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CodeNect.Admin.Web.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CodeNect.Admin.Web.Pages;

[AllowAnonymous]
public class LoginModel : PageModel
{
    internal const string AccountClaim = "account_id";
    private const int MaxAttempts = 3;
    private readonly IDbContextFactory<ApplicationDbContext> _database;
    private readonly ILogger<LoginModel> _logger;

    public LoginModel(IDbContextFactory<ApplicationDbContext> database, ILogger<LoginModel> logger)
    {
        _database = database;
        _logger = logger;
    }

    [BindProperty, Required, StringLength(100)]
    public string Username { get; set; } = "";

    [BindProperty, Required, StringLength(255)]
    public string Password { get; set; } = "";

    public IActionResult OnGet() =>
        User.Identity?.IsAuthenticated == true ? LocalRedirect("/") : Page();

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return Failure("Enter your admin username and password.");

        try
        {
            await using var db = await _database.CreateDbContextAsync(cancellationToken);
            var username = Username.Trim().ToLowerInvariant();
            var matches = await db.Accounts
                .Where(account => account.Username.Trim().ToLower() == username)
                .Take(2)
                .ToListAsync(cancellationToken);

            var account = matches.Count == 1 ? matches[0] : null;
            if (account == null || string.IsNullOrWhiteSpace(account.AccountId) ||
                string.Equals(account.Status.Trim(), "LOCKED", StringComparison.OrdinalIgnoreCase))
                return Failure("The admin username or password is incorrect, or the account is locked.");

            var storedHash = account.Password.StartsWith("$2", StringComparison.Ordinal);
            var passwordMatches = storedHash
                ? Encoding.UTF8.GetByteCount(Password) <= 72 && BCrypt.Net.BCrypt.Verify(Password, account.Password)
                : CryptographicOperations.FixedTimeEquals(
                    SHA256.HashData(Encoding.UTF8.GetBytes(Password)),
                    SHA256.HashData(Encoding.UTF8.GetBytes(account.Password)));

            if (!passwordMatches)
            {
                account.LoginAttempts++;
                if (account.LoginAttempts >= MaxAttempts)
                    account.Status = "LOCKED";

                await db.SaveChangesAsync(cancellationToken);
                return Failure("The admin username or password is incorrect, or the account is locked.");
            }

            if (!storedHash)
            {
                if (Encoding.UTF8.GetByteCount(Password) > 72)
                    return Failure("This password must be reset before signing in.");

                account.Password = BCrypt.Net.BCrypt.HashPassword(Password);
            }

            db.Entry(account).Property(a => a.LoginAttempts).IsModified = true;
            account.LoginAttempts = 0;
            await db.SaveChangesAsync(cancellationToken);

            var scheme = CookieAuthenticationDefaults.AuthenticationScheme;
            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
                new Claim(ClaimTypes.Name, account.Username),
                new Claim(AccountClaim, account.AccountId)
            }, scheme);
            await HttpContext.SignInAsync(scheme, new ClaimsPrincipal(identity));
            return LocalRedirect("/");
        }
        catch (DbUpdateConcurrencyException)
        {
            return Failure("The account changed during sign-in. Please try again.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Admin sign-in failed.");
            return Failure("Sign-in is temporarily unavailable. Please try again.");
        }
    }

    private IActionResult Failure(string message)
    {
        ModelState.AddModelError(string.Empty, message);
        Password = "";
        ModelState.Remove(nameof(Password));
        return Page();
    }
}