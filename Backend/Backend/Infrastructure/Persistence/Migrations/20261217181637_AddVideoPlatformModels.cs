using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVideoPlatformModels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "VideoUrl",
                table: "Videos",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "Title",
                table: "Videos",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "ThumbnaiUrl",
                table: "Videos",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Videos",
                type: "character varying(5000)",
                maxLength: 5000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<Guid>(
                name: "ChannelId",
                table: "Videos",
                type: "uuid",
                nullable: true);

            // Заполняем канал автора для уже существующих видео (канал у пользователя один).
            migrationBuilder.Sql(
                """
                UPDATE "Videos" AS v
                SET "ChannelId" = c."Id"
                FROM "Channels" AS c
                WHERE c."UserId" = v."AuthorId";
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "ChannelId",
                table: "Videos",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ContentType",
                table: "Videos",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "CustomThumbnailKey",
                table: "Videos",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DurationSeconds",
                table: "Videos",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "FileSizeBytes",
                table: "Videos",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GeneratedThumbnailKey",
                table: "Videos",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Height",
                table: "Videos",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OriginalFileKey",
                table: "Videos",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PublishedAt",
                table: "Videos",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "Videos",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Visibility",
                table: "Videos",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Width",
                table: "Videos",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Depth",
                table: "Comments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "ParentCommentId",
                table: "Comments",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "VideoReactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    VideoId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsLike = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VideoReactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VideoReactions_User_UserId",
                        column: x => x.UserId,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_VideoReactions_Videos_VideoId",
                        column: x => x.VideoId,
                        principalTable: "Videos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VideoVariants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VideoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Format = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    Width = table.Column<int>(type: "integer", nullable: false),
                    Height = table.Column<int>(type: "integer", nullable: false),
                    BitrateKbps = table.Column<int>(type: "integer", nullable: false),
                    Codec = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    FileKey = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VideoVariants", x => x.Id);
                    table.CheckConstraint("CK_VideoVariants_BitrateKbps", "\"BitrateKbps\" >= 0");
                    table.CheckConstraint("CK_VideoVariants_Dimensions", "\"Width\" > 0 AND \"Height\" > 0");
                    table.CheckConstraint("CK_VideoVariants_FileSizeBytes", "\"FileSizeBytes\" >= 0");
                    table.ForeignKey(
                        name: "FK_VideoVariants_Videos_VideoId",
                        column: x => x.VideoId,
                        principalTable: "Videos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VideoViews",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VideoId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ViewedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    WatchedSeconds = table.Column<int>(type: "integer", nullable: false),
                    IsCompleted = table.Column<bool>(type: "boolean", nullable: false),
                    Source = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    IpAddress = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    UserAgent = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VideoViews", x => x.Id);
                    table.CheckConstraint("CK_VideoViews_WatchedSeconds", "\"WatchedSeconds\" >= 0");
                    table.ForeignKey(
                        name: "FK_VideoViews_User_UserId",
                        column: x => x.UserId,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_VideoViews_Videos_VideoId",
                        column: x => x.VideoId,
                        principalTable: "Videos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Videos_ChannelId",
                table: "Videos",
                column: "ChannelId");

            migrationBuilder.CreateIndex(
                name: "IX_Videos_PublishedAt",
                table: "Videos",
                column: "PublishedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Videos_Status_Visibility",
                table: "Videos",
                columns: new[] { "Status", "Visibility" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Videos_Dimensions",
                table: "Videos",
                sql: "(\"Width\" IS NULL OR \"Width\" > 0) AND (\"Height\" IS NULL OR \"Height\" > 0)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Videos_DurationSeconds",
                table: "Videos",
                sql: "\"DurationSeconds\" IS NULL OR \"DurationSeconds\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Videos_FileSizeBytes",
                table: "Videos",
                sql: "\"FileSizeBytes\" IS NULL OR \"FileSizeBytes\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Videos_ViewsCount",
                table: "Videos",
                sql: "\"ViewsCount\" >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_Comments_ParentCommentId",
                table: "Comments",
                column: "ParentCommentId");

            migrationBuilder.CreateIndex(
                name: "IX_Comments_VideoId_ParentCommentId",
                table: "Comments",
                columns: new[] { "VideoId", "ParentCommentId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Comments_Depth",
                table: "Comments",
                sql: "\"Depth\" >= 0 AND \"Depth\" <= 5");

            migrationBuilder.CreateIndex(
                name: "IX_VideoReactions_UserId_VideoId",
                table: "VideoReactions",
                columns: new[] { "UserId", "VideoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VideoReactions_VideoId",
                table: "VideoReactions",
                column: "VideoId");

            migrationBuilder.CreateIndex(
                name: "IX_VideoVariants_VideoId_Format_Width_Height",
                table: "VideoVariants",
                columns: new[] { "VideoId", "Format", "Width", "Height" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VideoViews_UserId_ViewedAt",
                table: "VideoViews",
                columns: new[] { "UserId", "ViewedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_VideoViews_VideoId_ViewedAt",
                table: "VideoViews",
                columns: new[] { "VideoId", "ViewedAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_Comments_Comments_ParentCommentId",
                table: "Comments",
                column: "ParentCommentId",
                principalTable: "Comments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Videos_Channels_ChannelId",
                table: "Videos",
                column: "ChannelId",
                principalTable: "Channels",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Comments_Comments_ParentCommentId",
                table: "Comments");

            migrationBuilder.DropForeignKey(
                name: "FK_Videos_Channels_ChannelId",
                table: "Videos");

            migrationBuilder.DropTable(
                name: "VideoReactions");

            migrationBuilder.DropTable(
                name: "VideoVariants");

            migrationBuilder.DropTable(
                name: "VideoViews");

            migrationBuilder.DropIndex(
                name: "IX_Videos_ChannelId",
                table: "Videos");

            migrationBuilder.DropIndex(
                name: "IX_Videos_PublishedAt",
                table: "Videos");

            migrationBuilder.DropIndex(
                name: "IX_Videos_Status_Visibility",
                table: "Videos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Videos_Dimensions",
                table: "Videos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Videos_DurationSeconds",
                table: "Videos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Videos_FileSizeBytes",
                table: "Videos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Videos_ViewsCount",
                table: "Videos");

            migrationBuilder.DropIndex(
                name: "IX_Comments_ParentCommentId",
                table: "Comments");

            migrationBuilder.DropIndex(
                name: "IX_Comments_VideoId_ParentCommentId",
                table: "Comments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Comments_Depth",
                table: "Comments");

            migrationBuilder.DropColumn(
                name: "ChannelId",
                table: "Videos");

            migrationBuilder.DropColumn(
                name: "ContentType",
                table: "Videos");

            migrationBuilder.DropColumn(
                name: "CustomThumbnailKey",
                table: "Videos");

            migrationBuilder.DropColumn(
                name: "DurationSeconds",
                table: "Videos");

            migrationBuilder.DropColumn(
                name: "FileSizeBytes",
                table: "Videos");

            migrationBuilder.DropColumn(
                name: "GeneratedThumbnailKey",
                table: "Videos");

            migrationBuilder.DropColumn(
                name: "Height",
                table: "Videos");

            migrationBuilder.DropColumn(
                name: "OriginalFileKey",
                table: "Videos");

            migrationBuilder.DropColumn(
                name: "PublishedAt",
                table: "Videos");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Videos");

            migrationBuilder.DropColumn(
                name: "Visibility",
                table: "Videos");

            migrationBuilder.DropColumn(
                name: "Width",
                table: "Videos");

            migrationBuilder.DropColumn(
                name: "Depth",
                table: "Comments");

            migrationBuilder.DropColumn(
                name: "ParentCommentId",
                table: "Comments");

            migrationBuilder.AlterColumn<string>(
                name: "VideoUrl",
                table: "Videos",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(2000)",
                oldMaxLength: 2000);

            migrationBuilder.AlterColumn<string>(
                name: "Title",
                table: "Videos",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<string>(
                name: "ThumbnaiUrl",
                table: "Videos",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(2000)",
                oldMaxLength: 2000,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Videos",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(5000)",
                oldMaxLength: 5000);
        }
    }
}
