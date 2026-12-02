using Microsoft.EntityFrameworkCore;
using CodeNect.Admin.Web.Models;

namespace CodeNect.Admin.Web.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; } = null!;
        public DbSet<Product> Products { get; set; } = null!;
        public DbSet<Branch> Branches { get; set; } = null!;
        public DbSet<Account> Accounts { get; set; } = null!;
        public DbSet<AuditLog> AuditLogs { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Existing catalog rows can have no price. The editor requires one when saving.
            modelBuilder.Entity<Product>().Property(product => product.Price).IsRequired(false);

            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.ToTable("user_accounts", "codenect");
                entity.Property(e => e.DateCreated).HasColumnType("timestamp without time zone");
                entity.Property(e => e.LastLogin).HasColumnType("timestamp without time zone");
            });

            modelBuilder.Entity<Branch>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.ToTable("branches", "codenect");
            });

            modelBuilder.Entity<Account>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.ToTable("account", "codenect");
                entity.Property(e => e.Password).IsConcurrencyToken();
                entity.Property(e => e.LoginAttempts).IsConcurrencyToken();
                entity.Property(e => e.Status).IsConcurrencyToken();
            });

            modelBuilder.Entity<AuditLog>(entity =>
            {
                entity.HasKey(e => e.LogId);
                entity.ToTable("system_audit_log", "codenect");
            });
        }
    }
}