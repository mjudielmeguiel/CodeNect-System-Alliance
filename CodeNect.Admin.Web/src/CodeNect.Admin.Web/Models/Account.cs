using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CodeNect.Admin.Web.Models
{
    [Table("account", Schema = "codenect")]
    public class Account
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("account_id")]
        [StringLength(100)]
        public string? AccountId { get; set; }

        [Column("owner_fullname")]
        [StringLength(255)]
        public string? OwnerFullName { get; set; }

        [Column("business_type")]
        public int? BusinessType { get; set; }

        [Column("address")]
        public string? Address { get; set; }

        [Column("contact")]
        [StringLength(50)]
        public string? Contact { get; set; }

        [Column("email")]
        [StringLength(150)]
        public string? Email { get; set; }

        [Column("serial_number")]
        [StringLength(100)]
        public string? SerialNumber { get; set; }

        [Required]
        [Column("username")]
        [StringLength(100)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [Column("password")]
        [StringLength(255)]
        public string Password { get; set; } = string.Empty;

        [Column("login_attempts")]
        public int LoginAttempts { get; set; } = 0;

        [Required]
        [Column("status")]
        [StringLength(20)]
        public string Status { get; set; } = "OFFLINE";

        [Column("created_at")]
        public DateTime DateCreated { get; set; } = DateTime.Now;

        [Required]
        [Column("account")]
        [StringLength(255)]
        public string AccountName { get; set; } = string.Empty;
    }
}