using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Teste_Pratico.Migrations
{
    /// <inheritdoc />
    public partial class MoveAdminSeedToDbInitializer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Users",
                keyColumn: "Id",
                keyValue: new Guid("1d35dd9b-661e-4790-8bea-cae6350c02c1"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "Id", "CreatedAt", "Email", "HashedPassword", "Name", "Phone", "Role" },
                values: new object[] { new Guid("1d35dd9b-661e-4790-8bea-cae6350c02c1"), new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), "leilacabeleleila@gmail.com", "AQAAAAEAAYagAAAAEA1QjwbmpaseWMlMnVe5IEQDL5/rqzXUzf1jQQPR90pP51uJGLLFlB8lH/H42s5k3w==", "Leila", "14123456789", 0 });
        }
    }
}
