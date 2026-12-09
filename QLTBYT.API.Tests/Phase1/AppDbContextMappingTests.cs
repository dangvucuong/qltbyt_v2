using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using QLTBYT.API.Data;
using QLTBYT.API.Models.Domain;
using QLTBYT.API.Models.Domain.Warehouse;

namespace QLTBYT.API.Tests.Phase1;

public class AppDbContextMappingTests
{
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=(local);Database=db_QLTBYT_NEW;Trusted_Connection=True;")
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public void Maps_Legacy_Table_Names_And_Manual_Keys()
    {
        using var context = CreateContext();
        var model = context.Model;

        Assert.Equal("Quanlythietbi", model.FindEntityType(typeof(Device))!.GetTableName());
        Assert.Equal("Taikhoan", model.FindEntityType(typeof(UserAccount))!.GetTableName());
        Assert.Equal("LogThietbi", model.FindEntityType(typeof(DeviceEvent))!.GetTableName());
        Assert.Equal("ThongtinHS", model.FindEntityType(typeof(LegalDocument))!.GetTableName());
        Assert.Equal("DMthuocvattu", model.FindEntityType(typeof(MedicineCommodity))!.GetTableName());

        var deviceOrg = model.FindEntityType(typeof(Device))!
            .FindNavigation(nameof(Device.Organization))!
            .ForeignKey;
        Assert.Equal(nameof(Device.OrganizationId), deviceOrg.Properties.Single().Name);

        Assert.True(model.FindEntityType(typeof(DeviceStatus))!.FindPrimaryKey()!.Properties.Single().ValueGenerated == ValueGenerated.Never);
        Assert.True(model.FindEntityType(typeof(Country))!.FindPrimaryKey()!.Properties.Single().ValueGenerated == ValueGenerated.Never);
        Assert.True(model.FindEntityType(typeof(Notification))!.FindPrimaryKey()!.Properties.Single().ValueGenerated == ValueGenerated.Never);
        Assert.True(model.FindEntityType(typeof(MedicineBatch))!.FindPrimaryKey()!.Properties.Single().ValueGenerated == ValueGenerated.Never);
    }

    [Fact]
    public void Exposes_Required_DbSets()
    {
        using var context = CreateContext();

        Assert.NotNull(context.Devices);
        Assert.NotNull(context.UserAccounts);
        Assert.NotNull(context.PersonnelRecords);
        Assert.NotNull(context.DeviceEvents);
        Assert.NotNull(context.LegalDocuments);
        Assert.NotNull(context.Notifications);
        Assert.NotNull(context.NotificationReadStatuses);
        Assert.NotNull(context.MedicineCommodities);
        Assert.NotNull(context.StockImports);
        Assert.NotNull(context.StockExports);
    }
}
