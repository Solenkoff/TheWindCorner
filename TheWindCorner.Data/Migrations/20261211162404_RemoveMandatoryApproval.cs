using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TheWindCorner.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveMandatoryApproval : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsApproved",
                table: "WantedItems");

            migrationBuilder.DropColumn(
                name: "IsApproved",
                table: "Spots");

            migrationBuilder.DropColumn(
                name: "IsApproved",
                table: "Items");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsApproved",
                table: "WantedItems",
                type: "bit",
                nullable: false,
                defaultValue: false,
                comment: "If the wanted item has been approved for listing");

            migrationBuilder.AddColumn<bool>(
                name: "IsApproved",
                table: "Spots",
                type: "bit",
                nullable: false,
                defaultValue: false,
                comment: "If the spot has been approved for listing");

            migrationBuilder.AddColumn<bool>(
                name: "IsApproved",
                table: "Items",
                type: "bit",
                nullable: false,
                defaultValue: false,
                comment: "If the Item has been approved for listing");
        }
    }
}
