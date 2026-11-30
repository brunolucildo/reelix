using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Reelix.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountDeletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "supabase_user_id",
                table: "user_accounts",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deletion_requested_at",
                table: "user_accounts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deletion_scheduled_for",
                table: "user_accounts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "purged_at",
                table: "user_accounts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_accounts_deletion_scheduled_for",
                table: "user_accounts",
                column: "deletion_scheduled_for",
                filter: "deletion_scheduled_for IS NOT NULL AND purged_at IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_user_accounts_deletion_scheduled_for",
                table: "user_accounts");

            migrationBuilder.DropColumn(
                name: "deletion_requested_at",
                table: "user_accounts");

            migrationBuilder.DropColumn(
                name: "deletion_scheduled_for",
                table: "user_accounts");

            migrationBuilder.DropColumn(
                name: "purged_at",
                table: "user_accounts");

            migrationBuilder.AlterColumn<Guid>(
                name: "supabase_user_id",
                table: "user_accounts",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
