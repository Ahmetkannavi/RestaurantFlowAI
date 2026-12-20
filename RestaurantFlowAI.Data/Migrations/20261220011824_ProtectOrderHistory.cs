using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestaurantFlowAI.Data.Migrations
{
    /// <inheritdoc />
    public partial class ProtectOrderHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Durum kodları ilk şemanın sabit değerleridir.
            migrationBuilder.Sql("""
                CREATE TRIGGER TR_Orders_LockClosed BEFORE UPDATE ON Orders
                WHEN OLD.ClosedAt IS NOT NULL
                BEGIN
                    SELECT RAISE(ABORT, 'Kapatılmış sipariş değiştirilemez.');
                END;

                CREATE TRIGGER TR_OrderItems_LockInsert BEFORE INSERT ON OrderItems
                WHEN (SELECT Status FROM Orders WHERE Id = NEW.OrderId) <> 0
                BEGIN
                    SELECT RAISE(ABORT, 'Yalnızca bekleyen siparişe kalem eklenebilir.');
                END;

                CREATE TRIGGER TR_OrderItems_LockUpdate BEFORE UPDATE ON OrderItems
                WHEN NEW.OrderId <> OLD.OrderId OR NEW.ProductId <> OLD.ProductId
                    OR NEW.UnitPriceCents <> OLD.UnitPriceCents
                    OR (SELECT Status FROM Orders WHERE Id = OLD.OrderId) <> 0
                BEGIN
                    SELECT RAISE(ABORT, 'Yalnızca bekleyen siparişin adedi değiştirilebilir.');
                END;

                CREATE TRIGGER TR_OrderItems_LockKitchenDelete BEFORE DELETE ON OrderItems
                WHEN (SELECT Status FROM Orders WHERE Id = OLD.OrderId) IN (1, 2)
                BEGIN
                    SELECT RAISE(ABORT, 'Mutfağa gönderilen siparişin kalemi silinemez.');
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER TR_OrderItems_LockKitchenDelete;
                DROP TRIGGER TR_OrderItems_LockUpdate;
                DROP TRIGGER TR_OrderItems_LockInsert;
                DROP TRIGGER TR_Orders_LockClosed;
                """);
        }
    }
}
