using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Reelix.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddModeration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "hidden_by_moderator",
                table: "user_ratings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "blocks",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    blocker_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    blocked_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_blocks", x => x.id);
                    table.CheckConstraint("CK_blocks_distinct_accounts", "blocker_account_id <> blocked_account_id");
                    table.ForeignKey(
                        name: "FK_blocks_user_accounts_blocked_account_id",
                        column: x => x.blocked_account_id,
                        principalTable: "user_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_blocks_user_accounts_blocker_account_id",
                        column: x => x.blocker_account_id,
                        principalTable: "user_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "reports",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    reporter_account_id = table.Column<Guid>(type: "uuid", nullable: true),
                    target_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    target_id = table.Column<Guid>(type: "uuid", nullable: false),
                    target_owner_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reason = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    details = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    snapshot = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    closed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reports", x => x.id);
                    table.CheckConstraint("CK_reports_details_length", "details IS NULL OR char_length(details) <= 300");
                    table.CheckConstraint("CK_reports_reason", "reason IN ('Spam', 'Harassment', 'Inappropriate', 'Spoiler', 'Other')");
                    table.CheckConstraint("CK_reports_status", "status IN ('Open', 'Resolved', 'Dismissed')");
                    table.CheckConstraint("CK_reports_target_type", "target_type IN ('Comment', 'Profile', 'Rating')");
                    table.ForeignKey(
                        name: "FK_reports_user_accounts_reporter_account_id",
                        column: x => x.reporter_account_id,
                        principalTable: "user_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_reports_user_accounts_target_owner_account_id",
                        column: x => x.target_owner_account_id,
                        principalTable: "user_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_blocks_blocked",
                table: "blocks",
                column: "blocked_account_id");

            migrationBuilder.CreateIndex(
                name: "UX_blocks_pair",
                table: "blocks",
                columns: new[] { "blocker_account_id", "blocked_account_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_reports_reporter",
                table: "reports",
                column: "reporter_account_id");

            migrationBuilder.CreateIndex(
                name: "IX_reports_status_created",
                table: "reports",
                columns: new[] { "status", "created_at", "id" });

            migrationBuilder.CreateIndex(
                name: "IX_reports_target_owner",
                table: "reports",
                column: "target_owner_account_id");

            migrationBuilder.CreateIndex(
                name: "UX_reports_open_per_reporter_target",
                table: "reports",
                columns: new[] { "reporter_account_id", "target_type", "target_id" },
                unique: true,
                filter: "status = 'Open' AND reporter_account_id IS NOT NULL");

            // Only the API reads these tables: RLS on and no access for the Data API roles (as the other tables).
            migrationBuilder.Sql(
                """
                DO $$
                DECLARE
                    table_name text;
                    role_name text;
                BEGIN
                    FOREACH table_name IN ARRAY ARRAY['reports', 'blocks'] LOOP
                        EXECUTE format('ALTER TABLE public.%I ENABLE ROW LEVEL SECURITY', table_name);
                        EXECUTE format('REVOKE ALL ON TABLE public.%I FROM PUBLIC', table_name);
                        FOREACH role_name IN ARRAY ARRAY['anon', 'authenticated', 'service_role'] LOOP
                            IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = role_name) THEN
                                EXECUTE format('REVOKE ALL ON TABLE public.%I FROM %I', table_name, role_name);
                            END IF;
                        END LOOP;
                    END LOOP;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "blocks");

            migrationBuilder.DropTable(
                name: "reports");

            migrationBuilder.DropColumn(
                name: "hidden_by_moderator",
                table: "user_ratings");
        }
    }
}
