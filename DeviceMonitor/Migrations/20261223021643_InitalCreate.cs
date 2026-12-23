using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeviceMonitor1.Migrations
{
    /// <inheritdoc />
    public partial class InitalCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "T_Alarms",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AlarmMessage = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    StartAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EndAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    IsAcked = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T_Alarms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "T_Readings",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PointName = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Value = table.Column<double>(type: "REAL", nullable: false),
                    SampleTime = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T_Readings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "T_Users",
                columns: table => new
                {
                    UserId = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserName = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    UserPassword = table.Column<string>(type: "TEXT", nullable: false),
                    UserEmail = table.Column<string>(type: "TEXT", nullable: false),
                    RegisterTime = table.Column<DateTime>(type: "TEXT", nullable: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T_Users", x => x.UserId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_T_Alarms_IsAcked",
                table: "T_Alarms",
                column: "IsAcked");

            migrationBuilder.CreateIndex(
                name: "IX_T_Alarms_StartAt",
                table: "T_Alarms",
                column: "StartAt");

            migrationBuilder.CreateIndex(
                name: "IX_T_Readings_PointName_SampleTime",
                table: "T_Readings",
                columns: new[] { "PointName", "SampleTime" });

            migrationBuilder.CreateIndex(
                name: "IX_T_Readings_SampleTime",
                table: "T_Readings",
                column: "SampleTime");

            migrationBuilder.CreateIndex(
                name: "IX_T_Users_IsDeleted",
                table: "T_Users",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_T_Users_UserName",
                table: "T_Users",
                column: "UserName");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "T_Alarms");

            migrationBuilder.DropTable(
                name: "T_Readings");

            migrationBuilder.DropTable(
                name: "T_Users");
        }
    }
}
