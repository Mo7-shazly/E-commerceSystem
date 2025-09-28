using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace myShop_Web.Migrations
{
    /// <inheritdoc />
    public partial class updateImegToImage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Imeg",
                table: "Products",
                newName: "Image");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Image",
                table: "Products",
                newName: "Imeg");
        }
    }
}
