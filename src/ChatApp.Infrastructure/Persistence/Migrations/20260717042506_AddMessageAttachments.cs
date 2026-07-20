using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChatApp.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMessageAttachments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "FileUrl",
                table: "MessageAttachments",
                newName: "StorageKey");

            migrationBuilder.RenameColumn(
                name: "FileType",
                table: "MessageAttachments",
                newName: "ContentType");

            migrationBuilder.AlterColumn<string>(
                name: "StorageKey",
                table: "MessageAttachments",
                type: "character varying(512)",
                maxLength: 512,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(2048)",
                oldMaxLength: 2048);

            migrationBuilder.AddColumn<string>(
                name: "FileName",
                table: "MessageAttachments",
                type: "character varying(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "attachment");

            migrationBuilder.AddColumn<long>(
                name: "FileSize",
                table: "MessageAttachments",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FileName",
                table: "MessageAttachments");

            migrationBuilder.DropColumn(
                name: "FileSize",
                table: "MessageAttachments");

            migrationBuilder.AlterColumn<string>(
                name: "StorageKey",
                table: "MessageAttachments",
                type: "character varying(2048)",
                maxLength: 2048,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(512)",
                oldMaxLength: 512);

            migrationBuilder.RenameColumn(
                name: "StorageKey",
                table: "MessageAttachments",
                newName: "FileUrl");

            migrationBuilder.RenameColumn(
                name: "ContentType",
                table: "MessageAttachments",
                newName: "FileType");
        }
    }
}
