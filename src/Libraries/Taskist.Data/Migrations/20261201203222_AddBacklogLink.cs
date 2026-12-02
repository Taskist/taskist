using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taskist.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBacklogLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BacklogLink",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SourceId = table.Column<int>(type: "int", nullable: false),
                    TargetId = table.Column<int>(type: "int", nullable: false),
                    LinkType = table.Column<int>(type: "int", nullable: false),
                    CreatedById = table.Column<int>(type: "int", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BacklogLink", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BacklogLink_Backlog_SourceId",
                        column: x => x.SourceId,
                        principalTable: "Backlog",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_BacklogLink_Backlog_TargetId",
                        column: x => x.TargetId,
                        principalTable: "Backlog",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_BacklogLink_User_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "User",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_BacklogLink_CreatedById",
                table: "BacklogLink",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_BacklogLink_SourceId_TargetId",
                table: "BacklogLink",
                columns: new[] { "SourceId", "TargetId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BacklogLink_TargetId_LinkType",
                table: "BacklogLink",
                columns: new[] { "TargetId", "LinkType" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BacklogLink");
        }
    }
}
