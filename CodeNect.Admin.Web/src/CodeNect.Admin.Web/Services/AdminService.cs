using System.ComponentModel.DataAnnotations;
using Npgsql;
using Microsoft.AspNetCore.Components.Authorization;
using CodeNect.Admin.Web.Pages;
using Microsoft.EntityFrameworkCore;
using CodeNect.Admin.Web.Data;
using CodeNect.Admin.Web.Models;

namespace CodeNect.Admin.Web.Services
{
    public interface IAdminService
    {
        // User Management
        Task<List<User>> GetUsersAsync(string? accountId = null, string? branchId = null);
        Task<User?> GetUserByIdAsync(int id);
        Task<User> CreateUserAsync(User user, string password);
        Task<bool> UpdateUserAsync(User user, string? newPassword = null);
        Task<bool> DeleteUserAsync(int id);
        Task<bool> IsUsernameExistsAsync(string username, int? excludeId = null);

        // Branch Management
        Task<List<Branch>> GetBranchesAsync(string? accountId = null);
        Task<Branch?> GetBranchByIdAsync(int id);
        Task<Branch> CreateBranchAsync(Branch branch);
        Task<bool> UpdateBranchAsync(Branch branch);
        Task<bool> DeleteBranchAsync(int id);

        Task<List<Product>> GetProductsAsync();
        Task<List<VendorEntry>> GetVendorsAsync();
        Task<string?> LinkVendorAsync(string code, string branchId);
        Task<List<VendorProduct>> GetVendorProductsAsync(string code);
        Task<string?> UpdateVendorAsync(VendorEntry vendor);
        Task<Product?> GetProductAsync(int id);
        Task<string?> SaveProductAsync(Product product);
        Task<List<string>> GetProductCategoriesAsync();
        Task<string?> AddProductCategoryAsync(string name);

        // Account Management
        Task<Account?> GetAccountByIdAsync(string accountId);
        Task<List<Account>> GetAccountsAsync();

        IReadOnlyList<ReportType> ReportTypes { get; }
        Task<ReportCardCounts> GetReportCardCountsAsync(DateOnly day);
        Task<List<StockRow>> GetBranchStockAsync(string branch, string search, bool outOfStock, int offset, int limit);
        IAsyncEnumerable<StockRow> StreamBranchStockAsync(string branch, string search, bool outOfStock,
            CancellationToken cancellationToken);
        IAsyncEnumerable<OperationRow> StreamOperationReportsAsync(string type, string branch, DateOnly? from,
            DateOnly? through, bool completedOnly, CancellationToken cancellationToken);
        Task<SalesOverview> GetSalesOverviewAsync(string branch, DateOnly? from, DateOnly? through);
        Task<List<OperationRow>> GetOperationReportsAsync(string type, string branch, int offset, int limit,
            DateOnly? from = null, DateOnly? through = null, bool completedOnly = false);
        Task<ReportDetail?> GetOperationReportAsync(string type, string id);
        Task<bool> UpdateOperationReportAsync(string type, string id, string value, string? original);

        // Audit Logs
        Task<List<AuditLog>> GetAuditLogsAsync(
            string? searchText = null,
            string? actionType = null,
            string? moduleName = null,
            DateTime? dateFrom = null,
            DateTime? dateTo = null);
    }

    public partial class AdminService : IAdminService
    {
        private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;

        private readonly AuthenticationStateProvider _authentication;

        public AdminService(IDbContextFactory<ApplicationDbContext> dbFactory, AuthenticationStateProvider authentication)
        {
            _dbFactory = dbFactory;
            _authentication = authentication;
        }

        private async Task<string> GetAccountScopeAsync()
        {
            var identity = (await _authentication.GetAuthenticationStateAsync()).User;
            var accountId = identity.FindFirst(LoginModel.AccountClaim)?.Value;
            if (identity.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(accountId))
                throw new UnauthorizedAccessException("An admin account is required.");

            return accountId;
        }

        public async Task<List<User>> GetUsersAsync(string? accountId = null, string? branchId = null)
        {
            var scope = await GetAccountScopeAsync();
            using var context = await _dbFactory.CreateDbContextAsync();
            var query = context.Users.Where(u => u.AccountId == scope);

            if (!string.IsNullOrEmpty(accountId))
                query = query.Where(u => u.AccountId == accountId);

            if (!string.IsNullOrEmpty(branchId))
                query = query.Where(u => u.BranchId == branchId);

            return await query.OrderByDescending(u => u.DateCreated).ToListAsync();
        }

        public async Task<User?> GetUserByIdAsync(int id)
        {
            var scope = await GetAccountScopeAsync();
            using var context = await _dbFactory.CreateDbContextAsync();
            return await context.Users.SingleOrDefaultAsync(u => u.Id == id && u.AccountId == scope);
        }

        public async Task<User> CreateUserAsync(User user, string password)
        {
            var scope = await GetAccountScopeAsync();
            using var context = await _dbFactory.CreateDbContextAsync();
            user.AccountId = scope;
            user.BranchName = await GetAssignedBranchNameAsync(context, scope, user.BranchId);
            user.DateCreated = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8)).DateTime;
            user.Password = HashUserPassword(password);
            context.Users.Add(user);
            await SaveUserChangesAsync(context);
            return user;
        }

        public async Task<bool> UpdateUserAsync(User user, string? newPassword = null)
        {
            var scope = await GetAccountScopeAsync();
            using var context = await _dbFactory.CreateDbContextAsync();
            var existing = await context.Users.SingleOrDefaultAsync(u => u.Id == user.Id && u.AccountId == scope);
            if (existing == null) return false;

            existing.BranchName = await GetAssignedBranchNameAsync(context, scope, user.BranchId);
            existing.BranchId = user.BranchId;
            existing.FullName = user.FullName;
            existing.Username = user.Username;
            existing.UserType = user.UserType;
            existing.Contact = user.Contact;
            existing.Email = user.Email;
            existing.Status = user.Status;
            if (newPassword is not null)
                existing.Password = HashUserPassword(newPassword);

            await SaveUserChangesAsync(context);
            return true;
        }

        private static string HashUserPassword(string password)
        {
            if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
                throw new ArgumentException("Password must be at least 8 characters.");
            if (System.Text.Encoding.UTF8.GetByteCount(password) > 72)
                throw new ArgumentException("Password must be no more than 72 bytes.");

            return BCrypt.Net.BCrypt.HashPassword(password);
        }

        private static async Task SaveUserChangesAsync(ApplicationDbContext context)
        {
            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "user_accounts_uk_username" })
            {
                throw new ArgumentException("That username is already in use.", exception);
            }
        }

        public async Task<bool> DeleteUserAsync(int id)
        {
            var scope = await GetAccountScopeAsync();
            using var context = await _dbFactory.CreateDbContextAsync();
            var user = await context.Users.SingleOrDefaultAsync(u => u.Id == id && u.AccountId == scope);
            if (user == null) return false;
            context.Users.Remove(user);
            return await context.SaveChangesAsync() > 0;
        }

        private static async Task<string> GetAssignedBranchNameAsync(ApplicationDbContext context, string scope, string? branchId)
        {
            var branch = await context.Branches.SingleOrDefaultAsync(b => b.AccountId == scope && b.BranchId == branchId);
            return branch?.BranchName ?? throw new ArgumentException("Choose a branch belonging to your admin account.");
        }

        public async Task<bool> IsUsernameExistsAsync(string username, int? excludeId = null)
        {
            var scope = await GetAccountScopeAsync();
            using var context = await _dbFactory.CreateDbContextAsync();
            return await context.Users.AnyAsync(u => u.AccountId == scope && u.Username.ToLower() == username.ToLower() && u.Id != excludeId);
        }

        public async Task<List<Branch>> GetBranchesAsync(string? accountId = null)
        {
            var scope = await GetAccountScopeAsync();
            using var context = await _dbFactory.CreateDbContextAsync();
            var query = context.Branches.Where(b => b.AccountId == scope);

            if (!string.IsNullOrEmpty(accountId))
                query = query.Where(b => b.AccountId == accountId);

            return await query.OrderBy(b => b.BranchName).ToListAsync();
        }

        public async Task<Branch?> GetBranchByIdAsync(int id)
        {
            var scope = await GetAccountScopeAsync();
            using var context = await _dbFactory.CreateDbContextAsync();
            return await context.Branches.SingleOrDefaultAsync(b => b.Id == id && b.AccountId == scope);
        }

        public async Task<Branch> CreateBranchAsync(Branch branch)
        {
            var scope = await GetAccountScopeAsync();
            using var context = await _dbFactory.CreateDbContextAsync();
            context.Branches.Add(branch);
            await context.SaveChangesAsync();
            return branch;
        }

        public async Task<bool> UpdateBranchAsync(Branch branch)
        {
            var scope = await GetAccountScopeAsync();
            using var context = await _dbFactory.CreateDbContextAsync();
            var existing = await context.Branches.SingleOrDefaultAsync(b => b.Id == branch.Id && b.AccountId == scope);
            if (existing == null) return false;

            branch.AccountId = scope;
            context.Entry(existing).CurrentValues.SetValues(branch);
            return await context.SaveChangesAsync() > 0;
        }

        public async Task<bool> DeleteBranchAsync(int id)
        {
            var scope = await GetAccountScopeAsync();
            using var context = await _dbFactory.CreateDbContextAsync();
            var branch = await context.Branches.SingleOrDefaultAsync(b => b.Id == id && b.AccountId == scope);
            if (branch == null) return false;
            context.Branches.Remove(branch);
            return await context.SaveChangesAsync() > 0;
        }

        public async Task<List<Product>> GetProductsAsync()
        {
            var scope = await GetAccountScopeAsync();
            await using var context = await _dbFactory.CreateDbContextAsync();
            var products = await context.Products.AsNoTracking()
                .Where(product => product.AccountId == scope)
                .OrderBy(product => product.Description).ThenBy(product => product.Id).ToListAsync();
            if (products.Count == 0) return products;

            await context.Database.OpenConnectionAsync();
            await using var command = Command(context.Database.GetDbConnection(), @"
                SELECT p.id, min(v.price)
                FROM codenect.admin_inventory_file p
                JOIN codenect.vendor_products v ON trim(v.barcode) = p.barcode AND v.vendor_code = trim(p.vendor_code)
                WHERE p.account_id = @account AND v.price IS NOT NULL
                GROUP BY p.id
                HAVING min(v.price) = max(v.price)", scope);
            var byId = products.ToDictionary(product => product.Id);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                if (byId.TryGetValue(reader.GetInt32(0), out var product))
                    product.VendorCaseCost = reader.GetDecimal(1);
            }
            return products;
        }

        public async Task<Product?> GetProductAsync(int id)
        {
            var scope = await GetAccountScopeAsync();
            await using var context = await _dbFactory.CreateDbContextAsync();
            return await context.Products.AsNoTracking()
                .SingleOrDefaultAsync(product => product.Id == id && product.AccountId == scope);
        }

        public async Task<List<string>> GetProductCategoriesAsync()
        {
            var scope = await GetAccountScopeAsync();
            await using var context = await _dbFactory.CreateDbContextAsync();
            await context.Database.OpenConnectionAsync();
            await using var command = Command(context.Database.GetDbConnection(), @"
                SELECT min(trim(category_name)) AS name
                FROM codenect.product_categories
                WHERE account_id = @account AND upper(trim(status)) = 'ACTIVE'
                  AND char_length(trim(category_name)) BETWEEN 1 AND 100
                GROUP BY lower(trim(category_name))
                ORDER BY lower(trim(category_name))", scope);

            await using var reader = await command.ExecuteReaderAsync();
            var categories = new List<string>();
            while (await reader.ReadAsync())
                categories.Add(reader.GetString(0));
            return categories;
        }

        public async Task<string?> AddProductCategoryAsync(string name)
        {
            var scope = await GetAccountScopeAsync();
            name = name.Trim();
            if (name.Length is 0 or > 100)
                return "Enter a category name between 1 and 100 characters.";

            await using var context = await _dbFactory.CreateDbContextAsync();
            await using var transaction = await context.Database.BeginTransactionAsync();
            var connection = context.Database.GetDbConnection();
            await using var lockCommand = Command(connection, @"
                SELECT pg_advisory_xact_lock(hashtextextended(
                    concat_ws(chr(31), 'product-category', @account, lower(@name)), 0))", scope);
            lockCommand.Parameters.AddWithValue("name", name);
            await lockCommand.ExecuteNonQueryAsync();

            await using var command = Command(connection, @"
                INSERT INTO codenect.product_categories
                    (account_id, category_name, ""s/a_aisle_id"", ""s/a_aisle_number"", ""w/h_aisle_id"", ""w/h_aisle_number"")
                SELECT @account, @name, '', '', '', ''
                WHERE NOT EXISTS (
                    SELECT 1 FROM codenect.product_categories
                    WHERE account_id = @account AND lower(trim(category_name)) = lower(@name)
                )", scope);
            command.Parameters.AddWithValue("name", name);
            if (await command.ExecuteNonQueryAsync() == 0)
                return "A category with this name already exists in your account.";

            await transaction.CommitAsync();
            return null;
        }

        public async Task<string?> SaveProductAsync(Product product)
        {
            var scope = await GetAccountScopeAsync();
            product.AccountId = scope;
            product.Barcode = product.Barcode.Trim();
            product.Category = string.IsNullOrWhiteSpace(product.Category) ? null : product.Category.Trim();
            product.Description = product.Description.Trim();
            product.Sku = string.IsNullOrWhiteSpace(product.Sku) ? null : product.Sku.Trim();

            var validationResults = new List<ValidationResult>();
            if (!Validator.TryValidateObject(product, new ValidationContext(product), validationResults, true))
                return validationResults[0].ErrorMessage ?? "Check the product details.";

            await using var context = await _dbFactory.CreateDbContextAsync();
            var catalog = context.Products.Where(item => item.AccountId == scope);
            var existing = product.Id == 0 ? null : await catalog.SingleOrDefaultAsync(item => item.Id == product.Id);
            if (product.Id != 0 && existing is null)
                return "Product not found.";

            if (product.Sku is not null && product.Sku != existing?.Sku &&
                await catalog.AnyAsync(item => item.Id != product.Id && item.Sku == product.Sku))
                return "That SKU is already used in your product catalog.";

            var originalBarcode = existing?.Barcode ?? product.Barcode;
            if (existing is null)
            {
                context.Products.Add(product);
            }
            else
            {
                var entry = context.Entry(existing);
                entry.CurrentValues.SetValues(product);
                // Serialize branch syncs even when the catalog row stayed the same.
                entry.Property(item => item.Price).IsModified = true;
            }

            try
            {
                await using var transaction = await context.Database.BeginTransactionAsync();
                await context.SaveChangesAsync();

                if (originalBarcode != product.Barcode)
                {
                    var connection = context.Database.GetDbConnection();
                    await using var conflict = Command(connection, @"
                        SELECT EXISTS (
                            SELECT 1 FROM codenect.inventory_information
                            WHERE account_id = @account AND barcode = @barcode
                        )", scope);
                    conflict.Parameters.AddWithValue("barcode", product.Barcode);
                    if (await conflict.ExecuteScalarAsync() is true)
                        return "That barcode is already used in branch inventory.";
                }

                await context.Database.ExecuteSqlInterpolatedAsync($@"
                    UPDATE codenect.inventory_information AS inventory
                    SET barcode = catalog.barcode,
                        sku = catalog.sku,
                        brand = catalog.brand,
                        descriptions = catalog.descriptions,
                        category = catalog.category,
                        size = catalog.size,
                        unit = catalog.unit,
                        price = catalog.price,
                        vendor_code = catalog.vendor_code,
                        vendor = catalog.vendor,
                        total = COALESCE(inventory.available, 0) * catalog.price
                    FROM codenect.admin_inventory_file AS catalog
                    WHERE inventory.account_id = {scope}
                      AND inventory.barcode = {originalBarcode}
                      AND catalog.account_id = inventory.account_id
                      AND catalog.id = {product.Id}
                      AND (inventory.barcode, inventory.sku, inventory.brand, inventory.descriptions,
                           inventory.category, inventory.size, inventory.unit, inventory.price,
                           inventory.vendor_code, inventory.vendor, inventory.total)
                          IS DISTINCT FROM
                          (catalog.barcode, catalog.sku, catalog.brand, catalog.descriptions,
                           catalog.category, catalog.size, catalog.unit, catalog.price,
                           catalog.vendor_code, catalog.vendor, COALESCE(inventory.available, 0) * catalog.price)");

                await transaction.CommitAsync();
                return null;
            }
            catch (DbUpdateConcurrencyException)
            {
                return "The product changed while you were editing. Reopen it and try again.";
            }
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "admin_inventory_file_uq_account_barcode" })
            {
                return "That barcode is already used in your product catalog.";
            }
            catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.StringDataRightTruncation)
            {
                return "Branch inventory supports up to 15 characters for barcode and SKU, 20 for size, and 10 each for unit and vendor code.";
            }
        }

        public async Task<Account?> GetAccountByIdAsync(string accountId)
        {
            var scope = await GetAccountScopeAsync();
            using var context = await _dbFactory.CreateDbContextAsync();
            return await context.Accounts.FirstOrDefaultAsync(a => a.AccountId == scope && a.AccountId == accountId);
        }

        public async Task<List<Account>> GetAccountsAsync()
        {
            var scope = await GetAccountScopeAsync();
            using var context = await _dbFactory.CreateDbContextAsync();
            return await context.Accounts.Where(a => a.AccountId == scope).OrderBy(a => a.AccountName).ToListAsync();
        }

        public async Task<List<AuditLog>> GetAuditLogsAsync(
            string? searchText = null,
            string? actionType = null,
            string? moduleName = null,
            DateTime? dateFrom = null,
            DateTime? dateTo = null)
        {
            var scope = await GetAccountScopeAsync();
            using var context = await _dbFactory.CreateDbContextAsync();
            var query = context.AuditLogs.Where(log => log.AccountId == scope);

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                query = query.Where(l =>
                    l.Username.Contains(searchText) ||
                    l.ActionDetails.Contains(searchText) ||
                    l.ModuleName.Contains(searchText));
            }

            if (!string.IsNullOrWhiteSpace(actionType))
            {
                query = query.Where(l => l.ActionType == actionType);
            }

            if (!string.IsNullOrWhiteSpace(moduleName))
            {
                query = query.Where(l => l.ModuleName == moduleName);
            }

            if (dateFrom.HasValue)
            {
                query = query.Where(l => l.ActionTime >= dateFrom.Value);
            }

            if (dateTo.HasValue)
            {
                query = query.Where(l => l.ActionTime <= dateTo.Value.AddDays(1).AddSeconds(-1));
            }

            return await query.OrderByDescending(l => l.ActionTime).Take(1000).ToListAsync();
        }
    }
}