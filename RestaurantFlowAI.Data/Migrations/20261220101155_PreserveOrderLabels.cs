using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestaurantFlowAI.Data.Migrations
{
    /// <inheritdoc />
    public partial class PreserveOrderLabels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TableNumberAtOpening",
                table: "Orders",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProductNameAtOrder",
                table: "OrderItems",
                type: "TEXT",
                nullable: true);

            // Önceki şemada yalnızca güncel etiketler var. Korumalar aynı işlemde geri kurulur.
            migrationBuilder.Sql("""
                DROP TRIGGER TR_Orders_LockClosed;
                DROP TRIGGER TR_OrderItems_LockUpdate;
                UPDATE Orders SET TableNumberAtOpening =
                    (SELECT TableNumber FROM RestaurantTables WHERE Id = Orders.RestaurantTableId);
                UPDATE OrderItems SET ProductNameAtOrder =
                    (SELECT Name FROM Products WHERE Id = OrderItems.ProductId);

                CREATE TRIGGER TR_Orders_LockClosed BEFORE UPDATE ON Orders
                WHEN OLD.ClosedAt IS NOT NULL
                BEGIN
                    SELECT RAISE(ABORT, 'Kapatılmış sipariş değiştirilemez.');
                END;

                CREATE TRIGGER TR_OrderItems_LockUpdate BEFORE UPDATE ON OrderItems
                WHEN NEW.OrderId <> OLD.OrderId OR NEW.ProductId <> OLD.ProductId
                    OR NEW.UnitPriceCents <> OLD.UnitPriceCents
                    OR (SELECT Status FROM Orders WHERE Id = OLD.OrderId) <> 0
                BEGIN
                    SELECT RAISE(ABORT, 'Yalnızca bekleyen siparişin adedi değiştirilebilir.');
                END;

                CREATE TRIGGER TR_OrderItems_LockName BEFORE UPDATE OF ProductNameAtOrder ON OrderItems
                WHEN NEW.ProductNameAtOrder IS NOT OLD.ProductNameAtOrder
                BEGIN
                    SELECT RAISE(ABORT, 'Sipariş kalemindeki ürün adı değiştirilemez.');
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER TR_OrderItems_LockName;
                ALTER TABLE Orders DROP COLUMN TableNumberAtOpening;
                ALTER TABLE OrderItems DROP COLUMN ProductNameAtOrder;
                """);
        }
    }
}
