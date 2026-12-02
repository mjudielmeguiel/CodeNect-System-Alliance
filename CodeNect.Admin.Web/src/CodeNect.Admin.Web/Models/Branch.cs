using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CodeNect.Admin.Web.Models
{
    [Table("branches", Schema = "codenect")]
    public class Branch : IValidatableObject
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("account_id")]
        [StringLength(100)]
        public string? AccountId { get; set; }

        [Column("account")]
        [StringLength(255)]
        public string? Account { get; set; }

        [Required]
        [Column("branch_id")]
        [StringLength(100)]
        public string BranchId { get; set; } = string.Empty;

        [Required]
        [Column("branch")]
        [StringLength(255)]
        public string BranchName { get; set; } = string.Empty;

        [Column("tin")]
        [StringLength(50)]
        public string? TIN { get; set; }

        [Column("tin_registered")]
        [StringLength(50)]
        public string? TINRegistered { get; set; }

        [Required]
        [Column("business_type")]
        [StringLength(100)]
        public string BusinessType { get; set; } = string.Empty;

        [Column("branch_photo")]
        [StringLength(255)]
        public string? BranchPhoto { get; set; }

        [Column("address")]
        [StringLength(255)]
        public string? Address { get; set; }

        [Column("email")]
        [StringLength(255)]
        public string? Email { get; set; }

        [Column("contact")]
        [StringLength(100)]
        public string? Contact { get; set; }

        [Column("manager")]
        [StringLength(255)]
        public string? Manager { get; set; }

        [Column("registration_date")]
        public DateTime? RegistrationDate { get; set; }

        [Column("sales", TypeName = "numeric(10,2)")]
        public decimal? Sales { get; set; }

        [Column("latitude"), Range(-90.0, 90.0)]
        public double? Latitude { get; set; }

        [Column("longitude"), Range(-180.0, 180.0)]
        public double? Longitude { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Latitude.HasValue != Longitude.HasValue)
                yield return new ValidationResult("Enter both latitude and longitude or clear both.",
                    new[] { nameof(Latitude), nameof(Longitude) });
        }

        [Column("status")]
        [StringLength(50)]
        public string? Status { get; set; }
    }

    public static class BusinessTypes
    {
        public const string MainOffice = "MAIN OFFICE";
        public const string Branch = "BRANCH";
        public const string RetailStore = "RETAIL STORE";
        public const string WholesaleOutlet = "WHOLESALE OUTLET";
        public const string FoodOutlet = "FOOD OUTLET";
        public const string ServiceCenter = "SERVICE CENTER";
        public const string Warehouse = "WAREHOUSE";
        public const string OfficeOnly = "OFFICE ONLY";

        public static readonly string[] AllTypes = new[]
        {
            MainOffice,
            Branch,
            RetailStore,
            WholesaleOutlet,
            FoodOutlet,
            ServiceCenter,
            Warehouse,
            OfficeOnly
        };
    }

    public static class BranchStatuses
    {
        public const string Active = "Active";
        public const string Inactive = "Inactive";
        public const string Pending = "Pending";

        public static readonly string[] AllStatuses = new[]
        {
            Active,
            Inactive,
            Pending
        };
    }
}