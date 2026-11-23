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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>(e =>
        {
            e.ToTable("customers");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);

            e.HasData(
                new Customer { Id = 1, Name = "Công ty Minh Phát", Status = CustomerStatus.Active },
                new Customer { Id = 2, Name = "Công ty An Khang", Status = CustomerStatus.Active });
        });

        modelBuilder.Entity<Contract>(e =>
        {
            e.ToTable("contracts");
            e.HasKey(x => x.Id);
            e.Property(x => x.ContractNo).IsRequired().HasMaxLength(50);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.HasIndex(x => x.ContractNo).IsUnique();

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
                Status = ContractStatus.Draft
            });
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
