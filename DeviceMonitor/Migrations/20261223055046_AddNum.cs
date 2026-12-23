using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeviceMonitor1.Migrations
{
    /// <inheritdoc />
    public partial class AddNum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Num",
                table: "T_Alarms",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Num",
                table: "T_Alarms");
        }
    }
}
