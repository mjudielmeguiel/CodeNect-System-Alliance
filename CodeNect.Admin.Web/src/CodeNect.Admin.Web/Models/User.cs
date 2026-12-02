using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CodeNect.Admin.Web.Models
{
    [Table("user_accounts", Schema = "codenect")]
    public class User
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("user_id")]
        public int? UserId { get; set; }

        [Column("account_id")]
        [StringLength(100)]
        public string? AccountId { get; set; }

        [Column("branch_id")]
        [StringLength(100)]
        public string? BranchId { get; set; }

        [Column("branch_name")]
        [StringLength(200)]
        public string? BranchName { get; set; }

        [Required]
        [Column("full_name")]
        [StringLength(300)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [Column("username")]
        [StringLength(100)]
        public string Username { get; set; } = string.Empty;

        [Column("password")]
        [StringLength(255)]
        public string Password { get; set; } = string.Empty;

        [Column("login_attempts")]
        public int LoginAttempts { get; set; } = 0;

        [Required]
        [Column("user_type")]
        [StringLength(50)]
        public string UserType { get; set; } = string.Empty;

        [Column("contact")]
        [StringLength(50)]
        public string? Contact { get; set; }

        [Column("email")]
        [StringLength(150)]
        public string? Email { get; set; }

        [Required]
        [Column("status")]
        [StringLength(20)]
        public string Status { get; set; } = "OFFLINE";

        [Column("date_created")]
        public DateTime DateCreated { get; set; } = DateTime.Now;

        [Column("last_login")]
        public DateTime? LastLogin { get; set; }
    }

    public static class UserRoles
    {
        public const string ITSupport = "IT Support";
        public const string BranchManager = "Branch Manager";
        public const string Supervisor = "Supervisor";
        public const string Cashier = "Cashier";
        public const string ReceivingDepartmentUnit = "Receiving Department Unit";
        public const string InventoryClerk = "Inventory Clerk";
        public const string SalesStaff = "Sales Staff";

        public static readonly string[] AllRoles = new[]
        {
            ITSupport,
            BranchManager,
            Supervisor,
            Cashier,
            ReceivingDepartmentUnit,
            InventoryClerk,
            SalesStaff
        };
    }
}