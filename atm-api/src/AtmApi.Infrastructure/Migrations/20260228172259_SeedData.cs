using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AtmApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SeedData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // User
            migrationBuilder.InsertData("Users",
                columns: ["Id", "Name"],
                values: new object[] { 1, "Pablo Mendez" });

            // Accounts
            migrationBuilder.InsertData("Accounts",
                columns: ["Id", "AccountNumber", "Balance", "LastWithdrawalDate", "UserId"],
                values: new object[] { 1, 1000000001L, 5000.00m, null, 1 });

            migrationBuilder.InsertData("Accounts",
                columns: ["Id", "AccountNumber", "Balance", "LastWithdrawalDate", "UserId"],
                values: new object[] { 2, 1000000002L, 2500.00m, null, 1 });

            // Cards — Card 1 activa (Account 1), Card 2 bloqueada (Account 2)
            migrationBuilder.InsertData("Cards",
                columns: ["Id", "CardNumber", "PinHash", "IsBlocked", "FailedAttempts", "AccountId"],
                values: new object[] { 1, "4111111111111111", "$2a$11$mQnI0STg7RS22e.rPGwos.bHBJjq1Sou/znR5UvvsaQcZZAfDBk.e", false, 0, 1 });

            migrationBuilder.InsertData("Cards",
                columns: ["Id", "CardNumber", "PinHash", "IsBlocked", "FailedAttempts", "AccountId"],
                values: new object[] { 2, "5500005555555559", "$2a$11$9x.B4iRV6pCeQn2TvVlJXOerXq1KphTmnKeivcgtA1cOt5WXP1Nli", true, 4, 2 });

            // Transactions — 15 retiros para Account 1 (para testear paginación)
            var baseDate = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
            for (int i = 1; i <= 15; i++)
            {
                migrationBuilder.InsertData("Transactions",
                    columns: ["Id", "Amount", "Type", "Timestamp", "AccountId", "CardId"],
                    values: new object[] { i, i * 50m, 0, baseDate.AddDays(i), 1, 1 });
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            for (int i = 1; i <= 15; i++)
                migrationBuilder.DeleteData("Transactions", "Id", i);
            migrationBuilder.DeleteData("Cards", "Id", new object[] { 1, 2 });
            migrationBuilder.DeleteData("Accounts", "Id", new object[] { 1, 2 });
            migrationBuilder.DeleteData("Users", "Id", 1);
        }
    }
}
