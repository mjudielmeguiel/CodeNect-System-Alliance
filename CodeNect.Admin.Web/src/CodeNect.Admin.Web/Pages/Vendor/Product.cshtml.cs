using CodeNect.Admin.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CodeNect.Admin.Web.Pages.Vendor;

public sealed class ProductModel : PageModel
{
    private readonly VendorPortalService _portal;
    private readonly ILogger<ProductModel> _logger;

    public ProductModel(VendorPortalService portal, ILogger<ProductModel> logger)
    {
        _portal = portal;
        _logger = logger;
    }

    [BindProperty] public VendorCatalogItem Item { get; set; } = new();
    public int? ProductId { get; private set; }
    private string VendorCode => User.FindFirst(VendorPortalService.VendorCodeClaim)!.Value;

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        ProductId = id;
        if (id is null) return Page();
        var item = (await _portal.GetCatalogAsync(VendorCode, id)).SingleOrDefault();
        if (item is null) return NotFound();
        Item = item;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id)
    {
        ProductId = id;
        if (!ModelState.IsValid) return Page();

        try
        {
            var error = await _portal.SaveCatalogItemAsync(VendorCode, User.Identity!.Name!, id, Item);
            if (error is null) return LocalRedirect("/vendor?tab=products");
            ModelState.AddModelError("", error);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Could not save a vendor product.");
            ModelState.AddModelError("", "The product couldn’t be saved. Please try again.");
        }
        return Page();
    }
}