using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RequestHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemovePlaceholderAdmin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "UserRoles",
                keyColumns: new[] { "RolesId", "UsersId" },
                keyValues: new object[] { 4, 1 });

            migrationBuilder.DeleteData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "Id", "CreatedAt", "DepartmentId", "Email", "FailedLoginCount", "FullName", "IsActive", "LockoutEnd", "PasswordHash", "UpdatedAt" },
                values: new object[] { 1, new DateTime(2026, 11, 27, 0, 0, 0, 0, DateTimeKind.Utc), 1, "admin@requesthub.local", 0, "System Admin", true, null, "temporary-hash-replaced-on-day-2", new DateTime(2026, 11, 27, 0, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.InsertData(
                table: "UserRoles",
                columns: new[] { "RolesId", "UsersId" },
                values: new object[] { 4, 1 });
        }
    }
}
