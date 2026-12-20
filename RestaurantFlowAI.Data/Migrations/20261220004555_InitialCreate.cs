using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestaurantFlowAI.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.Id);
                    table.CheckConstraint("CK_Categories_IsActive", "\"IsActive\" IN (0, 1)");
                    table.CheckConstraint("CK_Categories_Name", "length(\"Name\") BETWEEN 1 AND 100 AND instr(\"Name\", char(0)) = 0 AND \"Name\" = trim(\"Name\", char(9,10,11,12,13,32,133,160,5760,8192,8193,8194,8195,8196,8197,8198,8199,8200,8201,8202,8232,8233,8239,8287,12288))");
                });

            migrationBuilder.CreateTable(
                name: "RestaurantTables",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TableNumber = table.Column<int>(type: "INTEGER", nullable: false),
                    Capacity = table.Column<int>(type: "INTEGER", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RestaurantTables", x => x.Id);
                    table.CheckConstraint("CK_RestaurantTables_Capacity", "typeof(\"Capacity\") = 'integer' AND \"Capacity\" BETWEEN 1 AND 2147483647");
                    table.CheckConstraint("CK_RestaurantTables_IsActive", "\"IsActive\" IN (0, 1)");
                    table.CheckConstraint("CK_RestaurantTables_TableNumber", "typeof(\"TableNumber\") = 'integer' AND \"TableNumber\" BETWEEN 1 AND 2147483647");
                });

            migrationBuilder.CreateTable(
                name: "Products",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CategoryId = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    PriceCents = table.Column<long>(type: "INTEGER", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Products", x => x.Id);
                    table.CheckConstraint("CK_Products_IsActive", "\"IsActive\" IN (0, 1)");
                    table.CheckConstraint("CK_Products_Name", "length(\"Name\") BETWEEN 1 AND 100 AND instr(\"Name\", char(0)) = 0 AND \"Name\" = trim(\"Name\", char(9,10,11,12,13,32,133,160,5760,8192,8193,8194,8195,8196,8197,8198,8199,8200,8201,8202,8232,8233,8239,8287,12288))");
                    table.CheckConstraint("CK_Products_Price", "typeof(\"PriceCents\") = 'integer' AND \"PriceCents\" >= 0");
                    table.ForeignKey(
                        name: "FK_Products_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Orders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RestaurantTableId = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<long>(type: "INTEGER", nullable: false),
                    ClosedAt = table.Column<long>(type: "INTEGER", nullable: true),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    PaymentMethod = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Orders", x => x.Id);
                    table.CheckConstraint("CK_Orders_ClosedAt", "\"ClosedAt\" IS NULL OR (typeof(\"ClosedAt\") = 'integer' AND \"ClosedAt\" BETWEEN \"CreatedAt\" AND 3155378975999999999)");
                    table.CheckConstraint("CK_Orders_CreatedAt", "typeof(\"CreatedAt\") = 'integer' AND \"CreatedAt\" BETWEEN 0 AND 3155378975999999999");
                    table.CheckConstraint("CK_Orders_StatusAndPayment", "(\"Status\" IN (0, 1, 2) AND \"ClosedAt\" IS NULL AND \"PaymentMethod\" IS NULL)\nOR (\"Status\" = 3 AND \"ClosedAt\" IS NOT NULL\n    AND \"PaymentMethod\" IS NOT NULL AND \"PaymentMethod\" IN (0, 1))\nOR (\"Status\" = 4 AND \"ClosedAt\" IS NOT NULL AND \"PaymentMethod\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_Orders_RestaurantTables_RestaurantTableId",
                        column: x => x.RestaurantTableId,
                        principalTable: "RestaurantTables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrderItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    OrderId = table.Column<int>(type: "INTEGER", nullable: false),
                    ProductId = table.Column<int>(type: "INTEGER", nullable: false),
                    Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    UnitPriceCents = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderItems", x => x.Id);
                    table.CheckConstraint("CK_OrderItems_Quantity", "typeof(\"Quantity\") = 'integer' AND \"Quantity\" BETWEEN 1 AND 2147483647");
                    table.CheckConstraint("CK_OrderItems_UnitPrice", "typeof(\"UnitPriceCents\") = 'integer' AND \"UnitPriceCents\" >= 0");
                    table.ForeignKey(
                        name: "FK_OrderItems_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderItems_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Categories_Name",
                table: "Categories",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_OrderId",
                table: "OrderItems",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_ProductId",
                table: "OrderItems",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_RestaurantTableId",
                table: "Orders",
                column: "RestaurantTableId");

            migrationBuilder.CreateIndex(
                name: "UX_Orders_ActiveTable",
                table: "Orders",
                column: "RestaurantTableId",
                unique: true,
                filter: "\"Status\" IN (0, 1, 2)");

            migrationBuilder.CreateIndex(
                name: "IX_Products_CategoryId_Name",
                table: "Products",
                columns: new[] { "CategoryId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RestaurantTables_TableNumber",
                table: "RestaurantTables",
                column: "TableNumber",
                unique: true);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER TR_Orders_KeepHistory
                BEFORE DELETE ON Orders
                WHEN OLD.ClosedAt IS NOT NULL
                BEGIN
                    SELECT RAISE(ABORT, 'Kapatılmış sipariş silinemez.');
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER TR_OrderItems_KeepHistory
                BEFORE DELETE ON OrderItems
                WHEN EXISTS (SELECT 1 FROM Orders WHERE Id = OLD.OrderId AND ClosedAt IS NOT NULL)
                BEGIN
                    SELECT RAISE(ABORT, 'Kapatılmış siparişin kalemi silinemez.');
                END;
                """);

            // Tanıtım verileri yalnızca bu geçiş ilk kez uygulandığında eklenir.
            migrationBuilder.InsertData(
                table: "Categories",
                columns: new[] { "Id", "Name", "IsActive" },
                values: new object[,]
                {
                    { 1, "İçecekler", true },
                    { 2, "Tatlılar", true }
                });

            migrationBuilder.InsertData(
                table: "Products",
                columns: new[] { "Id", "CategoryId", "Name", "PriceCents", "IsActive" },
                values: new object[,]
                {
                    { 1, 1, "Türk Kahvesi", 7500L, true },
                    { 2, 1, "Çay", 2500L, true },
                    { 3, 2, "Sütlaç", 9500L, true }
                });

            migrationBuilder.InsertData(
                table: "RestaurantTables",
                columns: new[] { "Id", "TableNumber", "Capacity", "IsActive" },
                values: new object[,]
                {
                    { 1, 1, 2, true },
                    { 2, 2, 4, true },
                    { 3, 3, 4, true }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrderItems");

            migrationBuilder.DropTable(
                name: "Orders");

            migrationBuilder.DropTable(
                name: "Products");

            migrationBuilder.DropTable(
                name: "RestaurantTables");

            migrationBuilder.DropTable(
                name: "Categories");
        }
    }
}
