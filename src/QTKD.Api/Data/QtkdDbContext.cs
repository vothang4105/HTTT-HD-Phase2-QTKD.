using Microsoft.EntityFrameworkCore;
using QTKD.Api.Models;

namespace QTKD.Api.Data;

public class QtkdDbContext : DbContext
{
    public QtkdDbContext(DbContextOptions<QtkdDbContext> options) : base(options)
    {
    }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<PriceList> PriceLists => Set<PriceList>();
    public DbSet<PriceItem> PriceItems => Set<PriceItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 1. Cấu hình Customer
        modelBuilder.Entity<Customer>(entity =>
        {
            entity.ToTable("Customers");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Name).IsRequired().HasMaxLength(200);
            entity.Property(c => c.Status).IsRequired().HasMaxLength(50).HasDefaultValue("Active");
            entity.Property(c => c.Email).HasMaxLength(150);
            entity.Property(c => c.Phone).HasMaxLength(50);
            entity.Property(c => c.Address).HasMaxLength(300);
            entity.Property(c => c.CreatedAt).HasDefaultValueSql("now()");
        });

        // 2. Cấu hình Contract & Quan hệ Customer - Contract (1-N)
        modelBuilder.Entity<Contract>(entity =>
        {
            entity.ToTable("Contracts");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.ContractNo).IsRequired().HasMaxLength(50);
            entity.HasIndex(c => c.ContractNo).IsUnique();

            entity.Property(c => c.Status).IsRequired().HasMaxLength(50).HasDefaultValue("Draft");
            entity.Property(c => c.TotalValue).HasPrecision(18, 2).HasDefaultValue(0);
            entity.Property(c => c.Description).HasMaxLength(500);
            entity.Property(c => c.CreatedAt).HasDefaultValueSql("now()");

            entity.HasOne(c => c.Customer)
                  .WithMany(cust => cust.Contracts)
                  .HasForeignKey(c => c.CustomerId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // 3. Cấu hình PriceList
        modelBuilder.Entity<PriceList>(entity =>
        {
            entity.ToTable("PriceLists");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Name).IsRequired().HasMaxLength(200);
            entity.Property(p => p.Status).IsRequired().HasMaxLength(50).HasDefaultValue("Active");
            entity.Property(p => p.EffectiveDate).IsRequired();
            entity.Property(p => p.CreatedAt).HasDefaultValueSql("now()");
        });

        // 4. Cấu hình PriceItem & Quan hệ PriceList - PriceItem (1-N)
        modelBuilder.Entity<PriceItem>(entity =>
        {
            entity.ToTable("PriceItems");
            entity.HasKey(pi => pi.Id);
            entity.Property(pi => pi.ServiceCode).IsRequired().HasMaxLength(50);
            entity.Property(pi => pi.ServiceName).IsRequired().HasMaxLength(200);
            entity.Property(pi => pi.UnitPrice).HasPrecision(18, 2).IsRequired();

            entity.HasIndex(pi => new { pi.PriceListId, pi.ServiceCode }).IsUnique();

            entity.HasOne(pi => pi.PriceList)
                  .WithMany(pl => pl.PriceItems)
                  .HasForeignKey(pi => pi.PriceListId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // 5. Nạp dữ liệu mẫu ban đầu (Seed Data cho Tuần 5)
        SeedInitialData(modelBuilder);
    }

    private static void SeedInitialData(ModelBuilder modelBuilder)
    {
        // 2 Khách hàng mẫu
        modelBuilder.Entity<Customer>().HasData(
            new Customer
            {
                Id = 1,
                Name = "Công ty TNHH Minh Phát",
                Status = "Active",
                Email = "contact@minhphat.vn",
                Phone = "0901234567",
                Address = "123 Lê Lợi, Q.1, TP.HCM",
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Customer
            {
                Id = 2,
                Name = "Công ty Cổ phần Vận tải Toàn Cầu",
                Status = "Active",
                Email = "info@toancau-logistics.vn",
                Phone = "0987654321",
                Address = "456 Nguyễn Huệ, Q.1, TP.HCM",
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        );

        // 1 Hợp đồng mẫu trạng thái Draft (Hợp đồng HD-2026-018 của Công ty Minh Phát)
        modelBuilder.Entity<Contract>().HasData(
            new Contract
            {
                Id = 1,
                ContractNo = "HD-2026-018",
                CustomerId = 1,
                StartDate = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc),
                EndDate = new DateTime(2027, 3, 1, 0, 0, 0, DateTimeKind.Utc),
                Status = "Draft",
                TotalValue = 150000000m,
                Description = "Hợp đồng dịch vụ logistics và vận tải năm 2026",
                CreatedAt = new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc)
            }
        );

        // 1 Bảng giá mẫu
        modelBuilder.Entity<PriceList>().HasData(
            new PriceList
            {
                Id = 1,
                Name = "Bảng giá dịch vụ Logistics tiêu chuẩn 2026",
                EffectiveDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                Status = "Active",
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        );

        // 2 Mục đơn giá mẫu của Bảng giá trên
        modelBuilder.Entity<PriceItem>().HasData(
            new PriceItem
            {
                Id = 1,
                PriceListId = 1,
                ServiceCode = "SRV-TRANS-01",
                ServiceName = "Vận chuyển hàng hóa nội thành xe tải 2 tấn",
                UnitPrice = 1200000m
            },
            new PriceItem
            {
                Id = 2,
                PriceListId = 1,
                ServiceCode = "SRV-WAREHOUSE-01",
                ServiceName = "Lưu kho tiêu chuẩn theo m3/tháng",
                UnitPrice = 350000m
            }
        );
    }
}
