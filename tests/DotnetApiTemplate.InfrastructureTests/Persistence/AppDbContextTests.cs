using DotnetApiTemplate.Domain.Entities;
using DotnetApiTemplate.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DotnetApiTemplate.InfrastructureTests.Persistence;

public class AppDbContextTests
{
    private readonly AppDbContext _context;

    public AppDbContextTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        _context = new AppDbContext(options);
    }

    [Fact]
    public void Model_ContainsAllExpectedEntities()
    {
        // Arrange
        var model = _context.Model;

        // Assert
        Assert.NotNull(model.FindEntityType(typeof(User)));
        Assert.NotNull(model.FindEntityType(typeof(Role)));
        Assert.NotNull(model.FindEntityType(typeof(UserRole)));
        Assert.NotNull(model.FindEntityType(typeof(Product)));
        Assert.NotNull(model.FindEntityType(typeof(Category)));
    }

    [Fact]
    public void User_HasCorrectTableAndSchema()
    {
        var entity = _context.Model.FindEntityType(typeof(User))!;

        Assert.Equal("User", entity.GetTableName());
        Assert.Equal("Auth", entity.GetSchema());
    }

    [Fact]
    public void User_HasUniqueUsernameAndEmailIndexes()
    {
        var entity = _context.Model.FindEntityType(typeof(User))!;

        var usernameIndex = entity.GetIndexes()
            .Single(x => x.Properties.Any(p => p.Name == nameof(User.Username)));

        var emailIndex = entity.GetIndexes()
            .Single(x => x.Properties.Any(p => p.Name == nameof(User.Email)));

        Assert.True(usernameIndex.IsUnique);
        Assert.True(emailIndex.IsUnique);
    }

    [Fact]
    public void Role_HasUniqueNameIndex()
    {
        var entity = _context.Model.FindEntityType(typeof(Role))!;

        var index = entity.GetIndexes()
            .Single(x => x.Properties.Any(p => p.Name == nameof(Role.Name)));

        Assert.True(index.IsUnique);
    }

    [Fact]
    public void UserRole_HasCompositePrimaryKey()
    {
        var entity = _context.Model.FindEntityType(typeof(UserRole))!;

        var primaryKey = entity.FindPrimaryKey();

        Assert.NotNull(primaryKey);
        Assert.Equal(2, primaryKey.Properties.Count);

        Assert.Collection(
            primaryKey.Properties,
            property => Assert.Equal(nameof(UserRole.UserId), property.Name),
            property => Assert.Equal(nameof(UserRole.RoleId), property.Name));
    }

    [Fact]
    public void UserRole_UserRelationship_UsesCascadeDelete()
    {
        var entity = _context.Model.FindEntityType(typeof(UserRole))!;

        var foreignKey = entity.GetForeignKeys()
            .Single(x => x.Properties.Any(p => p.Name == nameof(UserRole.UserId)));

        Assert.Equal(DeleteBehavior.Cascade, foreignKey.DeleteBehavior);
    }

    [Fact]
    public void UserRole_RoleRelationship_UsesRestrictDelete()
    {
        var entity = _context.Model.FindEntityType(typeof(UserRole))!;

        var foreignKey = entity.GetForeignKeys()
            .Single(x => x.Properties.Any(p => p.Name == nameof(UserRole.RoleId)));

        Assert.Equal(DeleteBehavior.Restrict, foreignKey.DeleteBehavior);
    }

    [Fact]
    public void Product_HasCorrectTableAndSchema()
    {
        var entity = _context.Model.FindEntityType(typeof(Product))!;

        Assert.Equal("Product", entity.GetTableName());
        Assert.Equal("Reference", entity.GetSchema());
    }

    [Fact]
    public void Product_HasUniqueSkuIndex()
    {
        var entity = _context.Model.FindEntityType(typeof(Product))!;

        var index = entity.GetIndexes()
            .Single(x => x.Properties.Any(p => p.Name == nameof(Product.Sku)));

        Assert.True(index.IsUnique);
    }

    [Fact]
    public void Product_HasCorrectPropertyConfigurations()
    {
        var entity = _context.Model.FindEntityType(typeof(Product))!;

        var sku = entity.FindProperty(nameof(Product.Sku))!;
        var barcode = entity.FindProperty(nameof(Product.BarCode))!;
        var name = entity.FindProperty(nameof(Product.Name))!;
        var unitPrice = entity.FindProperty(nameof(Product.UnitPrice))!;
        var isActive = entity.FindProperty(nameof(Product.IsActive))!;

        Assert.True(sku.IsNullable == false);
        Assert.Equal(50, sku.GetMaxLength());

        Assert.True(barcode.IsNullable);

        Assert.False(name.IsNullable);
        Assert.Equal(250, name.GetMaxLength());

        Assert.True(unitPrice.IsNullable);
        Assert.Equal(18, unitPrice.GetPrecision());
        Assert.Equal(2, unitPrice.GetScale());

        Assert.Equal(true, isActive.GetDefaultValue());
    }

    [Fact]
    public void Product_HasGlobalQueryFilter()
    {
        var entity = _context.Model.FindEntityType(typeof(Product))!;

        Assert.NotNull(entity.GetDeclaredQueryFilters());
    }

    [Fact]
    public void Category_HasCorrectTableAndSchema()
    {
        var entity = _context.Model.FindEntityType(typeof(Category))!;

        Assert.Equal("Category", entity.GetTableName());
        Assert.Equal("Reference", entity.GetSchema());
    }

    [Fact]
    public void Category_HasParentCategoryRelationshipWithRestrictDelete()
    {
        var entity = _context.Model.FindEntityType(typeof(Category))!;

        var foreignKey = entity.GetForeignKeys()
            .Single(x => x.Properties.Any(p => p.Name == nameof(Category.ParentCategoryId)));

        Assert.Equal(DeleteBehavior.Restrict, foreignKey.DeleteBehavior);
    }

    [Fact]
    public void Category_HasGlobalQueryFilter()
    {
        var entity = _context.Model.FindEntityType(typeof(Category))!;

        Assert.NotNull(entity.GetDeclaredQueryFilters());
    }

    [Fact]
    public void Category_IsActive_HasDefaultValueTrue()
    {
        var entity = _context.Model.FindEntityType(typeof(Category))!;

        var property = entity.FindProperty(nameof(Category.IsActive))!;

        Assert.Equal(true, property.GetDefaultValue());
    }
}
