using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taskist.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBacklogWatcher : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BacklogWatcher",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BacklogId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Watching = table.Column<bool>(type: "bit", nullable: false),
                    Source = table.Column<int>(type: "int", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BacklogWatcher", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BacklogWatcher_Backlog_BacklogId",
                        column: x => x.BacklogId,
                        principalTable: "Backlog",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_BacklogWatcher_User_UserId",
                        column: x => x.UserId,
                        principalTable: "User",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_BacklogWatcher_BacklogId_UserId",
                table: "BacklogWatcher",
                columns: new[] { "BacklogId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BacklogWatcher_UserId_Watching",
                table: "BacklogWatcher",
                columns: new[] { "UserId", "Watching" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BacklogWatcher");
        }
    }
}
