namespace RestaurantFlowAI.Tests;

public sealed class MenuTests
{
    [Fact]
    public void MenuEditsRespectCategoryAndActivation()
    {
        using var database = new TestDatabase();
        var services = database.Services;
        var categories = services.Categories;
        var products = services.Products;
        var category = categories.Create("  Öğle  ");
        Assert.Equal("Öğle", Assert.Single(categories.List("öĞ")).Name);
        categories.Update(category, "Yemekler");
        var id = products.Create(category, "Çorba", 80.25m);
        Assert.Throws<BusinessException>(() => products.Create(category, "çorBA", 10m));
        products.Update(id, category, "İşkembe", 90.01m);
        var row = Assert.Single(products.List("iş", category));
        Assert.Equal("Yemekler", row.CategoryName);
        Assert.Equal(90.01m, row.Price);
        Assert.Empty(products.List("iş", 1));
        Assert.Throws<BusinessException>(() => categories.Delete(category));
        categories.SetActive(category, false);
        Assert.False(Assert.Single(products.List(categoryId: category)).CanOrder);
        Assert.Throws<BusinessException>(() => products.Create(category, "Pilav", 10));
        categories.SetActive(category, true);
        products.SetActive(id, false);
        Assert.False(Assert.Single(products.List(categoryId: category)).CanOrder);
        products.SetActive(id, true);
        products.Delete(id);
        categories.Delete(category);
        Assert.Empty(categories.List("Yemekler"));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \t\u2009\u00A0")]
    [InlineData("a\0b")]
    public void InvalidNamesFail(string name)
    {
        using var database = new TestDatabase();
        Assert.Throws<BusinessException>(() => database.Services.Categories.Create(name));
        Assert.Throws<BusinessException>(() => database.Services.Products.Create(1, name, 1));
    }

    [Fact]
    public void DuplicateNamesAndInvalidPricesFail()
    {
        using var database = new TestDatabase();
        var services = database.Services;
        Assert.Throws<BusinessException>(() => services.Categories.Create(" içecekler "));
        Assert.Throws<BusinessException>(() => services.Categories.Update(1, "TATLILAR"));
        Assert.Throws<BusinessException>(() => services.Products.Create(1000, "Elma", 2));
        foreach (var price in new[] { -0.01m, 0m, 1.001m, long.MaxValue / 100m + 0.01m })
            Assert.Throws<BusinessException>(() => services.Products.SetPrice(1, price));
        Assert.Equal(75m, Assert.Single(services.Products.List("Kahvesi")).Price);
    }

    [Fact]
    public void TableNumbersCapacityAndAvailabilityAreValidated()
    {
        using var database = new TestDatabase();
        var tables = database.Services.Tables;
        var id = tables.Create(4, 2);
        tables.Update(id, 5, 8);
        Assert.Equal(8, tables.Available().Single(table => table.TableNumber == 5).Capacity);
        Assert.Throws<BusinessException>(() => tables.Create(5, 2));
        Assert.Throws<BusinessException>(() => tables.Create(0, 2));
        Assert.Throws<BusinessException>(() => tables.Update(id, 5, 0));
        tables.SetActive(id, false);
        Assert.DoesNotContain(tables.Available(), table => table.Id == id);
        Assert.Empty(tables.Occupied());
        tables.SetActive(id, true);
        tables.Delete(id);
        Assert.Equal(3, tables.Available().Count);
    }
}
