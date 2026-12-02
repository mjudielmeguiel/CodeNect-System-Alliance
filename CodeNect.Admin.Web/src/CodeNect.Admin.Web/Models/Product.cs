using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CodeNect.Admin.Web.Models;

[Table("admin_inventory_file", Schema = "codenect")]
public class Product : IValidatableObject
{
    [Column("id")]
    public int Id { get; set; }

    [Column("account_id"), StringLength(50), ConcurrencyCheck]
    public string AccountId { get; set; } = "";

    [Column("barcode"), Required, StringLength(30), ConcurrencyCheck]
    public string Barcode { get; set; } = "";

    [Column("sku"), StringLength(30)]
    public string? Sku { get; set; }

    [Column("descriptions"), Required, StringLength(255)]
    public string Description { get; set; } = "";

    [Column("brand"), StringLength(100)]
    public string? Brand { get; set; }

    [Column("category"), StringLength(100)]
    public string? Category { get; set; }

    [Column("size"), StringLength(50)]
    public string? Size { get; set; }

    [Column("unit"), StringLength(20)]
    public string? Unit { get; set; }

    [Column("price", TypeName = "numeric(10,2)"), Required, Range(typeof(decimal), "0", "99999999.99")]
    public decimal? Price { get; set; }

    [Column("vendor_code"), StringLength(20)]
    public string? VendorCode { get; set; }

    [Column("vendor"), StringLength(100)]
    public string? Vendor { get; set; }

    [NotMapped]
    public int? PiecesPerCase => int.TryParse(Unit, out var pieces) && pieces > 0 ? pieces : null;

    [NotMapped]
    public decimal? SellingPricePerCase => Price * PiecesPerCase;

    [NotMapped]
    public decimal? VendorCaseCost { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Price is decimal price && decimal.Round(price, 2) != price)
            yield return new ValidationResult("Enter a price with up to two decimal places.", new[] { nameof(Price) });
    }
}