using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace myShop_Web.Migrations
{
    /// <inheritdoc />
    public partial class UpdateOrderDetailsTableName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OrderDetailsj_OrderHeaders_OrderHeaderId",
                table: "OrderDetailsj");

            migrationBuilder.DropForeignKey(
                name: "FK_OrderDetailsj_Products_ProductId",
                table: "OrderDetailsj");

            migrationBuilder.DropPrimaryKey(
                name: "PK_OrderDetailsj",
                table: "OrderDetailsj");

            migrationBuilder.RenameTable(
                name: "OrderDetailsj",
                newName: "OrderDetails");

            migrationBuilder.RenameIndex(
                name: "IX_OrderDetailsj_ProductId",
                table: "OrderDetails",
                newName: "IX_OrderDetails_ProductId");

            migrationBuilder.RenameIndex(
                name: "IX_OrderDetailsj_OrderHeaderId",
                table: "OrderDetails",
                newName: "IX_OrderDetails_OrderHeaderId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_OrderDetails",
                table: "OrderDetails",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_OrderDetails_OrderHeaders_OrderHeaderId",
                table: "OrderDetails",
                column: "OrderHeaderId",
                principalTable: "OrderHeaders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_OrderDetails_Products_ProductId",
                table: "OrderDetails",
                column: "ProductId",
                principalTable: "Products",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OrderDetails_OrderHeaders_OrderHeaderId",
                table: "OrderDetails");

            migrationBuilder.DropForeignKey(
                name: "FK_OrderDetails_Products_ProductId",
                table: "OrderDetails");

            migrationBuilder.DropPrimaryKey(
                name: "PK_OrderDetails",
                table: "OrderDetails");

            migrationBuilder.RenameTable(
                name: "OrderDetails",
                newName: "OrderDetailsj");

            migrationBuilder.RenameIndex(
                name: "IX_OrderDetails_ProductId",
                table: "OrderDetailsj",
                newName: "IX_OrderDetailsj_ProductId");

            migrationBuilder.RenameIndex(
                name: "IX_OrderDetails_OrderHeaderId",
                table: "OrderDetailsj",
                newName: "IX_OrderDetailsj_OrderHeaderId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_OrderDetailsj",
                table: "OrderDetailsj",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_OrderDetailsj_OrderHeaders_OrderHeaderId",
                table: "OrderDetailsj",
                column: "OrderHeaderId",
                principalTable: "OrderHeaders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_OrderDetailsj_Products_ProductId",
                table: "OrderDetailsj",
                column: "ProductId",
                principalTable: "Products",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
