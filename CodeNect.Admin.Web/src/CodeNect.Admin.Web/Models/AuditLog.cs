using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CodeNect.Admin.Web.Models
{
    [Table("system_audit_log", Schema = "codenect")]
    public class AuditLog
    {
        [Key]
        [Column("log_id")]
        public int LogId { get; set; }

        [Required]
        [Column("account_id")]
        [StringLength(50)]
        public string AccountId { get; set; } = string.Empty;

        [Required]
        [Column("user_id")]
        [StringLength(50)]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [Column("username")]
        [StringLength(100)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [Column("branch_id")]
        [StringLength(50)]
        public string BranchId { get; set; } = string.Empty;

        [Required]
        [Column("action_type")]
        [StringLength(50)]
        public string ActionType { get; set; } = string.Empty;

        [Required]
        [Column("module_name")]
        [StringLength(100)]
        public string ModuleName { get; set; } = string.Empty;

        [Required]
        [Column("action_details")]
        public string ActionDetails { get; set; } = string.Empty;

        [Column("old_value")]
        public string? OldValue { get; set; }

        [Column("new_value")]
        public string? NewValue { get; set; }

        [Column("ip_address")]
        [StringLength(50)]
        public string? IpAddress { get; set; }

        [Column("device_name")]
        [StringLength(100)]
        public string? DeviceName { get; set; }

        [Required]
        [Column("action_time")]
        public DateTime ActionTime { get; set; } = DateTime.Now;
    }
}