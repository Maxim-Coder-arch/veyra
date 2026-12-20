using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RaiseVideoUploadFileSizeLimit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_VideoUploadSessions_FileSize",
                table: "VideoUploadSessions");

            migrationBuilder.AddCheckConstraint(
                name: "CK_VideoUploadSessions_FileSize",
                table: "VideoUploadSessions",
                sql: "\"FileSize\" > 0 AND \"FileSize\" <= 10737418240");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_VideoUploadSessions_FileSize",
                table: "VideoUploadSessions");

            migrationBuilder.AddCheckConstraint(
                name: "CK_VideoUploadSessions_FileSize",
                table: "VideoUploadSessions",
                sql: "\"FileSize\" > 0 AND \"FileSize\" <= 2147483648");
        }
    }
}
