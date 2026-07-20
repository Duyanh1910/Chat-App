using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChatApp.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddConversationParticipantRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Role",
                table: "ConversationParticipants",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Member");

            migrationBuilder.Sql(
                """
                UPDATE "ConversationParticipants" AS participant
                SET "Role" = 'Owner'
                FROM "Conversations" AS conversation
                WHERE participant."ConversationId" = conversation."Id"
                  AND participant."UserId" = conversation."CreatedById"
                  AND conversation."Type" = 'Group';
                """);

            migrationBuilder.CreateIndex(
                name: "IX_ConversationParticipants_Role",
                table: "ConversationParticipants",
                column: "Role");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ConversationParticipants_Role",
                table: "ConversationParticipants");

            migrationBuilder.DropColumn(
                name: "Role",
                table: "ConversationParticipants");
        }
    }
}
