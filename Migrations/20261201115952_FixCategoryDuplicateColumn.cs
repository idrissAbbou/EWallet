using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EWallet.Migrations
{
    /// <inheritdoc />
    public partial class FixCategoryDuplicateColumn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Transactions_Categories_CategoryIdCategorie",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_CategoryIdCategorie",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "CategoryIdCategorie",
                table: "Transactions");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CategoryIdCategorie",
                table: "Transactions",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_CategoryIdCategorie",
                table: "Transactions",
                column: "CategoryIdCategorie");

            migrationBuilder.AddForeignKey(
                name: "FK_Transactions_Categories_CategoryIdCategorie",
                table: "Transactions",
                column: "CategoryIdCategorie",
                principalTable: "Categories",
                principalColumn: "IdCategorie");
        }
    }
}
