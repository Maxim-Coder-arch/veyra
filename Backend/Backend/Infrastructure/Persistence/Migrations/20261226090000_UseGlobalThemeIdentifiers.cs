using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    public partial class UseGlobalThemeIdentifiers : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE "UserPreferences"
                SET "Theme" = 'dark'
                WHERE "Theme" NOT IN ('dark', 'light');
                """);

            migrationBuilder.AlterColumn<string>(
                name: "Theme",
                table: "UserPreferences",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "dark",
                oldClrType: typeof(string),
                oldType: "character varying(32)",
                oldMaxLength: 32,
                oldDefaultValue: "graphite");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE "UserPreferences"
                SET "Theme" = 'graphite'
                WHERE "Theme" = 'dark';
                """);

            migrationBuilder.AlterColumn<string>(
                name: "Theme",
                table: "UserPreferences",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "graphite",
                oldClrType: typeof(string),
                oldType: "character varying(32)",
                oldMaxLength: 32,
                oldDefaultValue: "dark");
        }
    }
}
