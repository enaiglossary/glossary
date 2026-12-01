using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace glossaryApi.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceMailjetWithAzureCommunicationEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MailjetApiKey",
                table: "NotificationSetting");

            migrationBuilder.DropColumn(
                name: "MailjetApiSecret",
                table: "NotificationSetting");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MailjetApiKey",
                table: "NotificationSetting",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MailjetApiSecret",
                table: "NotificationSetting",
                type: "nvarchar(max)",
                nullable: true);
        }
    }
}
