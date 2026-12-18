using GYMMANAGEMENTSYSTEM.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GYMMANAGEMENTSYSTEM.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261217170000_AddTrainerBookingCancellationFields")]
    public partial class AddTrainerBookingCancellationFields : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CompletedAtUtc",
                table: "TrainerBookings",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CancelledAtUtc",
                table: "TrainerBookings",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CancellationReason",
                table: "TrainerBookings",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CancelledByUserId",
                table: "TrainerBookings",
                type: "nvarchar(450)",
                nullable: true);

        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CompletedAtUtc",
                table: "TrainerBookings");

            migrationBuilder.DropColumn(
                name: "CancelledAtUtc",
                table: "TrainerBookings");

            migrationBuilder.DropColumn(
                name: "CancellationReason",
                table: "TrainerBookings");

            migrationBuilder.DropColumn(
                name: "CancelledByUserId",
                table: "TrainerBookings");
        }
    }
}
