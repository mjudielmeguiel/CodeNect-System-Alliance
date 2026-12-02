using CodeNect.Admin.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CodeNect.Admin.Web.Pages.Vendor;

public sealed class IndexModel : PageModel
{
    private readonly VendorPortalService _portal;
    private readonly ILogger<IndexModel> _logger;

    public IndexModel(VendorPortalService portal, ILogger<IndexModel> logger)
    {
        _portal = portal;
        _logger = logger;
    }

    public string Tab { get; private set; } = "";
    public string VendorCode => User.FindFirst(VendorPortalService.VendorCodeClaim)!.Value;
    public IReadOnlyList<VendorCatalogItem> Products { get; private set; } = Array.Empty<VendorCatalogItem>();
    public IReadOnlyList<VendorOrder> Orders { get; private set; } = Array.Empty<VendorOrder>();
    public IReadOnlyList<VendorOrderItem> Lines { get; private set; } = Array.Empty<VendorOrderItem>();
    public VendorOrder? Order { get; private set; }
    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync(string? tab, int? order)
    {
        Tab = tab is "products" or "orders" ? tab : "";
        try
        {
            if (Tab != "orders")
                Products = await _portal.GetCatalogAsync(VendorCode);
            if (Tab != "products")
            {
                Orders = await _portal.GetOrdersAsync(VendorCode, Tab == "orders" ? order : null);
                if (Tab == "orders" && order.HasValue)
                {
                    Order = Orders.SingleOrDefault();
                    if (Order is null) return NotFound();
                    Lines = await _portal.GetOrderItemsAsync(VendorCode, Order.Id);
                }
            }
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Could not load the vendor workspace.");
            Error = "The vendor data couldn’t be loaded. Refresh to try again.";
        }
        return Page();
    }

    public async Task<IActionResult> OnPostSignOutAsync()
    {
        await HttpContext.SignOutAsync(VendorPortalService.Scheme);
        return LocalRedirect("/vendor/login");
    }

    public static string Money(decimal? amount) => amount is decimal value ? $"₱{value:N2}" : "—";
}