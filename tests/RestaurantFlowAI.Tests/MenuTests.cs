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

    [Fact]
    public void OccupiedTableKeepsOrderHistoryWhenRenumbered()
    {
        using var database = new TestDatabase();
        var app = database.Services;
        int id = app.Tables.Create(20, 4);
        int historical = app.Orders.Open(id, new NewItem(1, 1));
        app.Kitchen.Start(historical);
        app.Kitchen.MarkReady(historical);
        app.Payments.Pay(historical, RestaurantFlowAI.Domain.PaymentMethod.Cash);
        int active = app.Orders.Open(id, new NewItem(1, 2));

        app.Tables.Update(id, 21, 8);
        Assert.Throws<BusinessException>(() => app.Tables.Update(id, 1, 10));
        Assert.Throws<BusinessException>(() => app.Tables.Update(id, 21, 0));
        Assert.Throws<BusinessException>(() => app.Tables.SetActive(id, false));
        Assert.Throws<BusinessException>(() => app.Tables.Delete(id));

        var table = Assert.Single(app.Tables.Occupied());
        Assert.Equal(new TableDto(id, 21, 8, true, active), table);
        Assert.Equal(20, app.Orders.Get(active).TableNumber);
        Assert.Equal(150m, app.Orders.Get(active).Total);
        Assert.Equal(20, app.Orders.Get(historical).TableNumber);
        Assert.Equal(75m, app.Orders.Get(historical).Total);
    }

    [Fact]
    public void ReleasingTableRequiresConfirmedOrderOrPayment()
    {
        using var database = new TestDatabase();
        var app = database.Services;
        int id = app.Tables.Create(20, 4);
        int first = app.Orders.Open(id, new NewItem(1, 1));
        var outdated = app.Orders.Get(first);
        app.Orders.Add(first, 1, 1);
        Assert.Throws<BusinessException>(() => app.Orders.CancelConfirmed(outdated));
        Assert.Equal(first, Assert.Single(app.Tables.Occupied()).ActiveOrderId);

        var confirmed = app.Orders.Get(first);
        app.Orders.CancelConfirmed(confirmed);
        var cancelled = app.Orders.Get(first);
        Assert.Equal(RestaurantFlowAI.Domain.OrderStatus.Cancelled, cancelled.Status);
        Assert.Equal(150m, cancelled.Total);
        Assert.Equal(2, cancelled.Items.Sum(item => item.Quantity));
        Assert.Null(cancelled.PaymentMethod);
        Assert.Empty(app.Tables.Occupied());
        Assert.Equal(0m, app.Dashboard.Get().Revenue);

        int second = app.Orders.Open(id, new NewItem(1, 1));
        app.Kitchen.Start(second);
        app.Kitchen.MarkReady(second);
        Assert.Throws<BusinessException>(() => app.Orders.CancelConfirmed(app.Orders.Get(second)));
        Assert.Equal(second, Assert.Single(app.Tables.Occupied()).ActiveOrderId);
        app.Payments.Pay(second, RestaurantFlowAI.Domain.PaymentMethod.Cash);
        Assert.Empty(app.Tables.Occupied());
        Assert.Equal(75m, app.Dashboard.Get().Revenue);
        Assert.Throws<BusinessException>(() => app.Tables.Delete(id));
    }
}
