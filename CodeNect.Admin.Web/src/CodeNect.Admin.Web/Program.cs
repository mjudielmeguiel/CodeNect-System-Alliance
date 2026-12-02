using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.EntityFrameworkCore;
using CodeNect.Admin.Web.Data;
using CodeNect.Admin.Web.Services;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages(options => options.Conventions.AuthorizeFolder("/Vendor", VendorPortalService.Policy));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = false;
    })
    .AddCookie(VendorPortalService.Scheme, options =>
    {
        options.LoginPath = "/vendor/login";
        options.Cookie.Name = "CodeNect.Vendor";
        options.Cookie.Path = "/vendor";
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = false;
    });
builder.Services.AddAuthorization(options => options.AddPolicy(VendorPortalService.Policy,
    policy => policy.AddAuthenticationSchemes(VendorPortalService.Scheme)
        .RequireAuthenticatedUser().RequireClaim(VendorPortalService.VendorCodeClaim)));
builder.Services.AddServerSideBlazor();

// Add MudBlazor Services
builder.Services.AddMudServices();

// Add DbContextFactory for PostgreSQL/Supabase
var connectionString = Environment.GetEnvironmentVariable("CODENECT_POSTGRES_CONNECTION")
    ?? builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrEmpty(connectionString))
{
    // Fallback for development configuration
    connectionString = builder.Configuration.GetConnectionString("SupabaseConnection");
}

builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString, npgsqlOptions =>
    {
        npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "codenect");
    }));

// Register custom services
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<VendorPortalService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();
app.MapBlazorHub().RequireAuthorization();
app.MapFallbackToPage("/_Host").RequireAuthorization();

app.Run();
