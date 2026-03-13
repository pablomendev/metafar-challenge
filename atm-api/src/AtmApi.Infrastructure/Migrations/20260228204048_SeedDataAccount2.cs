using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AtmApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SeedDataAccount2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 15 transactions for Account 2 (CardId = 2, blocked card — historical operations)
            var baseDate = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
            for (int i = 1; i <= 15; i++)
            {
                migrationBuilder.InsertData("Transactions",
                    columns: ["Id", "Amount", "Type", "Timestamp", "AccountId", "CardId"],
                    values: new object[] { 15 + i, i * 50m, 0, baseDate.AddDays(i), 2, 2 });
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            for (int i = 1; i <= 15; i++)
                migrationBuilder.DeleteData("Transactions", "Id", 15 + i);
        }
    }
}
