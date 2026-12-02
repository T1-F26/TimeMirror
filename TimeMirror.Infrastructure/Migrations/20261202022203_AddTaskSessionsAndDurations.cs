using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeMirror.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTaskSessionsAndDurations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ActualMinutes",
                table: "Tasks",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CompletionNotes",
                table: "Tasks",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PlannedMinutes",
                table: "Tasks",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SessionID",
                table: "ActivityRecords",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TaskSessions",
                columns: table => new
                {
                    SessionID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TaskID = table.Column<int>(type: "int", nullable: false),
                    StartTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TotalMinutes = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskSessions", x => x.SessionID);
                    table.ForeignKey(
                        name: "FK_TaskSessions_Tasks_TaskID",
                        column: x => x.TaskID,
                        principalTable: "Tasks",
                        principalColumn: "TaskID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActivityRecords_SessionID",
                table: "ActivityRecords",
                column: "SessionID");

            migrationBuilder.CreateIndex(
                name: "IX_TaskSessions_TaskID",
                table: "TaskSessions",
                column: "TaskID");

            migrationBuilder.AddForeignKey(
                name: "FK_ActivityRecords_TaskSessions_SessionID",
                table: "ActivityRecords",
                column: "SessionID",
                principalTable: "TaskSessions",
                principalColumn: "SessionID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ActivityRecords_TaskSessions_SessionID",
                table: "ActivityRecords");

            migrationBuilder.DropTable(
                name: "TaskSessions");

            migrationBuilder.DropIndex(
                name: "IX_ActivityRecords_SessionID",
                table: "ActivityRecords");

            migrationBuilder.DropColumn(
                name: "ActualMinutes",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "CompletionNotes",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "PlannedMinutes",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "SessionID",
                table: "ActivityRecords");
        }
    }
}
