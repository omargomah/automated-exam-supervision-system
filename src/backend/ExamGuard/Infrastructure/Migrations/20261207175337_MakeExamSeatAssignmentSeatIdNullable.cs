using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MakeExamSeatAssignmentSeatIdNullable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ExamSeatAssignments_ExamSessionId_SeatId",
                table: "ExamSeatAssignments");

            migrationBuilder.AlterColumn<Guid>(
                name: "SeatId",
                table: "ExamSeatAssignments",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.CreateIndex(
                name: "IX_ExamSeatAssignments_ExamSessionId_SeatId",
                table: "ExamSeatAssignments",
                columns: new[] { "ExamSessionId", "SeatId" },
                unique: true,
                filter: "[SeatId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ExamSeatAssignments_ExamSessionId_SeatId",
                table: "ExamSeatAssignments");

            migrationBuilder.AlterColumn<Guid>(
                name: "SeatId",
                table: "ExamSeatAssignments",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExamSeatAssignments_ExamSessionId_SeatId",
                table: "ExamSeatAssignments",
                columns: new[] { "ExamSessionId", "SeatId" },
                unique: true);
        }
    }
}
