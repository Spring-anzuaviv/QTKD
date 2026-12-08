using Microsoft.EntityFrameworkCore;
using QTKD.Api.Entities;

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
    public DbSet<ApprovalInstance> ApprovalInstances => Set<ApprovalInstance>();
    public DbSet<ContractHistory> ContractHistories => Set<ContractHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>(e =>
        {
            e.ToTable("customers");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            e.Property(x => x.Phone).HasMaxLength(20);
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);

            e.HasData(
                new Customer { Id = 1, Name = "Công ty Minh Phát", Phone = "0901234567", Email = "lienhe@minhphat.vn", Status = CustomerStatus.Active },
                new Customer { Id = 2, Name = "Công ty An Khang", Status = CustomerStatus.Active });
        });

        modelBuilder.Entity<Contract>(e =>
        {
            e.ToTable("contracts");
            e.HasKey(x => x.Id);
            e.Property(x => x.ContractNo).IsRequired().HasMaxLength(50);
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Region).HasMaxLength(100);
            e.Property(x => x.ServiceCode).HasMaxLength(50);
            e.Property(x => x.CreatedBy).IsRequired().HasMaxLength(100);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.HasIndex(x => x.ContractNo).IsUnique();
            // Concurrency token (cột hệ thống xmin của PostgreSQL): nếu hợp đồng bị đổi sau khi đã đọc thì
            // lần lưu sau thất bại, tránh PUT và submit chen nhau làm sai CTR-01/CTR-02.
            e.Property<uint>("Version").IsRowVersion();

            // Contract -> Customer (N-1). Không cho xóa Customer đang có hợp đồng.
            e.HasOne(x => x.Customer)
                .WithMany(c => c.Contracts)
                .HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasData(new Contract
            {
                Id = 1,
                ContractNo = "HD-2026-018",
                CustomerId = 1,
                StartDate = new DateOnly(2026, 1, 1),
                EndDate = new DateOnly(2026, 12, 31),
                Status = ContractStatus.Draft,
                // Cố ý để trống Name/Region/ServiceCode: demo "gửi khi thiếu dữ liệu -> thất bại".
                CreatedBy = "sales01"
            });
        });

        modelBuilder.Entity<ApprovalInstance>(e =>
        {
            e.ToTable("approval_instances");
            e.HasKey(x => x.Id);
            e.Property(x => x.IdempotencyKey).IsRequired().HasMaxLength(100);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.SubmittedBy).IsRequired().HasMaxLength(100);
            e.Property(x => x.Comment).IsRequired().HasMaxLength(1000);
            e.Property(x => x.CurrentStep).IsRequired().HasMaxLength(100);
            e.Property(x => x.CurrentApprover).IsRequired().HasMaxLength(200);

            e.HasOne(x => x.Contract).WithMany().HasForeignKey(x => x.ContractId).OnDelete(DeleteBehavior.Restrict);

            // AC05: tại một thời điểm mỗi hợp đồng chỉ có 1 approval instance đang Pending.
            // Request đồng thời cùng vượt qua bước kiểm tra sẽ bị DB chặn ở ràng buộc này.
            e.HasIndex(x => x.ContractId).IsUnique().HasFilter("\"Status\" = 'Pending'");
            // Cùng Idempotency-Key cho cùng hợp đồng chỉ ghi nhận 1 lần.
            e.HasIndex(x => new { x.ContractId, x.IdempotencyKey }).IsUnique();
        });

        modelBuilder.Entity<ContractHistory>(e =>
        {
            e.ToTable("contract_histories");
            e.HasKey(x => x.Id);
            e.Property(x => x.Action).IsRequired().HasMaxLength(50);
            e.Property(x => x.FromStatus).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.ToStatus).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.PerformedBy).IsRequired().HasMaxLength(100);
            e.Property(x => x.Comment).HasMaxLength(1000);
            e.HasOne(x => x.Contract).WithMany().HasForeignKey(x => x.ContractId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.ContractId);
        });

        modelBuilder.Entity<PriceList>(e =>
        {
            e.ToTable("price_lists");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).IsRequired().HasMaxLength(200);

            e.HasData(new PriceList { Id = 1, Name = "Bảng giá 2026", EffectiveDate = new DateOnly(2026, 1, 1) });
        });

        modelBuilder.Entity<PriceItem>(e =>
        {
            e.ToTable("price_items");
            e.HasKey(x => new { x.PriceListId, x.ServiceCode });
            e.Property(x => x.ServiceCode).IsRequired().HasMaxLength(50);
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);

            // PriceItem -> PriceList (N-1). Xóa bảng giá thì xóa luôn các dòng giá.
            e.HasOne(x => x.PriceList)
                .WithMany(p => p.Items)
                .HasForeignKey(x => x.PriceListId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasData(
                new PriceItem { PriceListId = 1, ServiceCode = "SVC-HOSTING", UnitPrice = 1500000m },
                new PriceItem { PriceListId = 1, ServiceCode = "SVC-SUPPORT", UnitPrice = 500000m });
        });
    }
}
