using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SofyFlix.API.Migrations
{
    /// <inheritdoc />
    public partial class AddVideoStates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "VideoStates",
                columns: table => new
                {
                    RoomId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    VideoId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    VideoTitle = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsPlaying = table.Column<bool>(type: "bit", nullable: false),
                    CurrentTime = table.Column<double>(type: "float", nullable: false),
                    Duration = table.Column<double>(type: "float", nullable: false),
                    PlaybackRate = table.Column<double>(type: "float", nullable: false),
                    LastUpdated = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastUpdatedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    LastUpdatedByUsername = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VideoStates", x => x.RoomId);
                    table.ForeignKey(
                        name: "FK_VideoStates_Rooms_RoomId",
                        column: x => x.RoomId,
                        principalTable: "Rooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VideoStates_LastUpdated",
                table: "VideoStates",
                column: "LastUpdated");

            migrationBuilder.CreateIndex(
                name: "IX_VideoStates_VideoId",
                table: "VideoStates",
                column: "VideoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VideoStates");
        }
    }
}
