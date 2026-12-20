using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Backend.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261220120000_SetGraphiteDefaultTheme")]
public sealed class SetGraphiteDefaultTheme : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        ChangeDefault(migrationBuilder, theme: "graphite", previous: "aurora");

    protected override void Down(MigrationBuilder migrationBuilder) =>
        ChangeDefault(migrationBuilder, theme: "aurora", previous: "graphite");

    private static void ChangeDefault(MigrationBuilder migrationBuilder, string theme, string previous)
    {
        migrationBuilder.AlterColumn<string>(
            name: "Theme",
            table: "UserPreferences",
            type: "character varying(32)",
            maxLength: 32,
            nullable: false,
            defaultValue: theme,
            oldClrType: typeof(string),
            oldType: "character varying(32)",
            oldMaxLength: 32,
            oldDefaultValue: previous);
    }
}
