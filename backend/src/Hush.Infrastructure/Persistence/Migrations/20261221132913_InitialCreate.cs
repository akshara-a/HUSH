using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hush.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "letters",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    Content = table.Column<string>(type: "character varying(4500)", maxLength: 4500, nullable: false),
                    Mood = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    Theme = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    WasPiiRedacted = table.Column<bool>(type: "boolean", nullable: false),
                    SupportRecommended = table.Column<bool>(type: "boolean", nullable: false),
                    SupportType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    DeletionTokenHash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    PublishedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ContentPurgedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_letters", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "moderation_results",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LetterId = table.Column<Guid>(type: "uuid", nullable: false),
                    Categories = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Severity = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    PublishDecision = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    PiiDetected = table.Column<bool>(type: "boolean", nullable: false),
                    SupportRecommended = table.Column<bool>(type: "boolean", nullable: false),
                    SupportType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Reason = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                    ModelName = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    PromptVersion = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ModerationSucceeded = table.Column<bool>(type: "boolean", nullable: false),
                    LatencyMs = table.Column<int>(type: "integer", nullable: false),
                    EvaluatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_moderation_results", x => x.Id);
                    table.ForeignKey(
                        name: "FK_moderation_results_letters_LetterId",
                        column: x => x.LetterId,
                        principalTable: "letters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "reactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LetterId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_reactions_letters_LetterId",
                        column: x => x.LetterId,
                        principalTable: "letters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "safety_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LetterId = table.Column<Guid>(type: "uuid", nullable: true),
                    EventType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Severity = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SupportShown = table.Column<bool>(type: "boolean", nullable: false),
                    SupportType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_safety_events", x => x.Id);
                    table.ForeignKey(
                        name: "FK_safety_events_letters_LetterId",
                        column: x => x.LetterId,
                        principalTable: "letters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_letters_expires_at_utc",
                table: "letters",
                column: "ExpiresAtUtc");

            migrationBuilder.CreateIndex(
                name: "ix_letters_status_expires_published",
                table: "letters",
                columns: new[] { "Status", "ExpiresAtUtc", "PublishedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "ix_letters_status_theme_expires",
                table: "letters",
                columns: new[] { "Status", "Theme", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "ix_moderation_results_expires_at_utc",
                table: "moderation_results",
                column: "ExpiresAtUtc");

            migrationBuilder.CreateIndex(
                name: "ix_moderation_results_letter_id",
                table: "moderation_results",
                column: "LetterId");

            migrationBuilder.CreateIndex(
                name: "ix_reactions_letter_type",
                table: "reactions",
                columns: new[] { "LetterId", "Type" });

            migrationBuilder.CreateIndex(
                name: "ix_safety_events_expires_at_utc",
                table: "safety_events",
                column: "ExpiresAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_safety_events_LetterId",
                table: "safety_events",
                column: "LetterId");

            migrationBuilder.CreateIndex(
                name: "ix_safety_events_occurred_at_utc",
                table: "safety_events",
                column: "OccurredAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "moderation_results");

            migrationBuilder.DropTable(
                name: "reactions");

            migrationBuilder.DropTable(
                name: "safety_events");

            migrationBuilder.DropTable(
                name: "letters");
        }
    }
}
