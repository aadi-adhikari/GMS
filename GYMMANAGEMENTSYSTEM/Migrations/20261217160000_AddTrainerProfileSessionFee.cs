using GYMMANAGEMENTSYSTEM.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GYMMANAGEMENTSYSTEM.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261217160000_AddTrainerProfileSessionFee")]
    public partial class AddTrainerProfileSessionFee : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "SessionFee",
                table: "TrainerProfiles",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SessionFee",
                table: "TrainerProfiles");
        }

        protected override void BuildTargetModel(ModelBuilder modelBuilder)
        {
            modelBuilder.HasAnnotation("ProductVersion", "10.0.16")
                .HasAnnotation("Relational:MaxIdentifierLength", 128);
            SqlServerModelBuilderExtensions.UseIdentityColumns(modelBuilder);

            modelBuilder.Entity("GYMMANAGEMENTSYSTEM.Models.TrainerProfile", b =>
            {
                b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("int");
                SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));
                b.Property<string>("Bio").IsRequired().HasColumnType("nvarchar(max)");
                b.Property<int>("ExperienceYears").HasColumnType("int");
                b.Property<decimal>("SessionFee").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
                b.Property<string>("Specialization").IsRequired().HasColumnType("nvarchar(max)");
                b.Property<string>("UserId").IsRequired().HasColumnType("nvarchar(450)");
                b.HasKey("Id");
                b.HasIndex("UserId").IsUnique();
                b.ToTable("TrainerProfiles");
            });
        }
    }
}
