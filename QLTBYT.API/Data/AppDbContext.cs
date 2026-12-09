using Microsoft.EntityFrameworkCore;
using QLTBYT.API.Models.Domain;
using QLTBYT.API.Models.Domain.Warehouse;

namespace QLTBYT.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<OrganizationType> OrganizationTypes => Set<OrganizationType>();
    public DbSet<DeviceType> DeviceTypes => Set<DeviceType>();
    public DbSet<DeviceStatus> DeviceStatuses => Set<DeviceStatus>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<DeviceFile> DeviceFiles => Set<DeviceFile>();
    public DbSet<DeviceCode> DeviceCodes => Set<DeviceCode>();
    public DbSet<DeviceEvent> DeviceEvents => Set<DeviceEvent>();
    public DbSet<DeviceSupply> DeviceSupplies => Set<DeviceSupply>();
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<EventKeyword> EventKeywords => Set<EventKeyword>();
    public DbSet<TaskType> TaskTypes => Set<TaskType>();
    public DbSet<UsageLog> UsageLogs => Set<UsageLog>();
    public DbSet<SystemAuditLog> SystemAuditLogs => Set<SystemAuditLog>();
    public DbSet<LegalDocument> LegalDocuments => Set<LegalDocument>();
    public DbSet<BiddingPackage> BiddingPackages => Set<BiddingPackage>();
    public DbSet<Personnel> PersonnelRecords => Set<Personnel>();
    public DbSet<PersonnelType> PersonnelTypes => Set<PersonnelType>();
    public DbSet<DocumentType> DocumentTypes => Set<DocumentType>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationReadStatus> NotificationReadStatuses => Set<NotificationReadStatus>();
    public DbSet<MedicineCommodity> MedicineCommodities => Set<MedicineCommodity>();
    public DbSet<MedicineBatch> MedicineBatches => Set<MedicineBatch>();
    public DbSet<StockImport> StockImports => Set<StockImport>();
    public DbSet<StockExport> StockExports => Set<StockExport>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasIndex(x => x.Code).IsUnique();
            entity.Property(x => x.Code).HasMaxLength(100);
            entity.Property(x => x.Name).HasMaxLength(200);
            entity.Property(x => x.Description).HasMaxLength(500);
        });

        modelBuilder.Entity<Permission>(entity =>
        {
            entity.HasIndex(x => x.Code).IsUnique();
            entity.Property(x => x.Code).HasMaxLength(100);
            entity.Property(x => x.Name).HasMaxLength(200);
            entity.Property(x => x.Group).HasMaxLength(100);
            entity.Property(x => x.Description).HasMaxLength(500);
        });

        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.HasKey(x => new { x.RoleId, x.PermissionId });
            entity.HasOne<Role>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne<Permission>().WithMany().HasForeignKey(x => x.PermissionId).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<UserAccount>()
            .HasOne(x => x.AssignedRole).WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<Device>(entity =>
        {
            entity.HasOne(d => d.Organization)
                .WithMany(o => o.Devices)
                .HasForeignKey(d => d.OrganizationId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(d => d.DeviceType)
                .WithMany(t => t.Devices)
                .HasForeignKey(d => d.TypeId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(d => d.DeviceStatus)
                .WithMany(s => s.Devices)
                .HasForeignKey(d => d.StatusId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Organization>(entity =>
        {
            entity.HasOne(o => o.OrganizationType)
                .WithMany()
                .HasForeignKey(o => o.TypeId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<DeviceFile>(entity =>
        {
            entity.HasOne(f => f.Device)
                .WithMany(d => d.Files)
                .HasForeignKey(f => f.DeviceId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<DeviceCode>(entity =>
        {
            entity.HasOne(c => c.Device)
                .WithMany(d => d.Codes)
                .HasForeignKey(c => c.DeviceId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<DeviceEvent>(entity =>
        {
            entity.HasOne(e => e.Device)
                .WithMany()
                .HasForeignKey(e => e.DeviceId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<NotificationReadStatus>(entity =>
        {
            entity.HasOne(s => s.Notification)
                .WithMany()
                .HasForeignKey(s => s.NotificationId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<EventKeyword>(entity =>
        {
            entity.Property(e => e.Keyword).IsFixedLength();
        });

        // Legacy PKs are int but not IDENTITY — callers assign Id from MAX()+1.
        modelBuilder.Entity<DeviceStatus>().Property(e => e.Id).ValueGeneratedNever();
        modelBuilder.Entity<Country>().Property(e => e.Id).ValueGeneratedNever();
        modelBuilder.Entity<Notification>().Property(e => e.Id).ValueGeneratedNever();
        modelBuilder.Entity<NotificationReadStatus>().Property(e => e.Id).ValueGeneratedNever();
        modelBuilder.Entity<MedicineCommodity>().Property(e => e.Id).ValueGeneratedNever();
        modelBuilder.Entity<MedicineBatch>().Property(e => e.Id).ValueGeneratedNever();
        modelBuilder.Entity<StockImport>().Property(e => e.Id).ValueGeneratedNever();
        modelBuilder.Entity<StockExport>().Property(e => e.Id).ValueGeneratedNever();
    }
}
