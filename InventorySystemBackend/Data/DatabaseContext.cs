using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace InventorySystemBackend.Data
{
    public class DatabaseContext : DbContext
    {
        private readonly IConfiguration config;

        public DatabaseContext(IConfiguration configuration)
        {
            config = configuration;
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseNpgsql(config.GetConnectionString("ConnString"));
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Fix for the 'Inventory' primary key error
            modelBuilder.Entity<Inventory>(entity =>
            {
                // Define the composite key using both IDs
                entity.HasKey(e => new { e.product_id, e.branch_id });

                // Ensure it maps to the lowercase table name in PostgreSQL
                entity.ToTable("inventory");
            });

            // 🔧 FIXED: Tell EF Core exactly what the PostgreSQL tables are named
            modelBuilder.Entity<InventoryBatch>().ToTable("inventory_batch");
            modelBuilder.Entity<InventoryBatchItems>().ToTable("inventory_batch_items");

<<<<<<< HEAD
            // Your existing mappings
            modelBuilder.Entity<Requests>().ToTable("request");
            modelBuilder.Entity<RequestItems>().ToTable("request_items");
            modelBuilder.Entity<RequestApprovals>().ToTable("request_approval");
=======
            modelBuilder.Entity<RequestItems>(entity =>
            {
                entity.ToTable("request_items");
            });

            modelBuilder.Entity<InventoryBatch>().ToTable("inventory_batch");

            modelBuilder.Entity<InventoryBatchItems>().ToTable("inventory_batch_items");

            modelBuilder.Entity<EmployeeProfiles>()
                .HasOne(e => e.EmployeeAuths)
                .WithOne(ea => ea.Employee)
                .HasForeignKey<EmployeeAuths>(ea => ea.employee_id);
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54
        }

        public DbSet<EmployeeProfiles> EmployeeProfiles { get; set; }
        public DbSet<EmployeeAuths> EmployeeAuths { get; set; }
        public DbSet<Branches> Branches { get; set; }
        public DbSet<Products> Products { get; set; }
        public DbSet<Inventory> Inventories { get; set; }
        public DbSet<SalesOrder> SalesOrders { get; set; }
        public DbSet<SalesOrderDetail> SalesOrderDetails { get; set; }
        public DbSet<Requests> Requests { get; set; }
        public DbSet<AuditLogs> AuditLogs { get; set; }
        public DbSet<ArchivedAccounts> ArchivedAccounts { get; set; }
        public DbSet<ArchivedProducts> ArchivedProducts { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Discounts> Discounts { get; set; }
        public DbSet<RequestItems> RequestItems { get; set; }
        public DbSet<InventoryBatch> InventoryBatch { get; set; }
        public DbSet<InventoryBatchItems> InventoryBatchItems { get; set; }
        public DbSet<RequestApprovals> RequestApprovals { get; set; }
        public DbSet<Delivery> Deliveries { get; set; }
        public DbSet<DeliveryItems> DeliveryItems { get; set; }
    }
}