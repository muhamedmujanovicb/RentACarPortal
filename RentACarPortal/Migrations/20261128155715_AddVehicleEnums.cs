using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RentACarPortal.Migrations
{
    /// <inheritdoc />
    public partial class AddVehicleEnums : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(name: "FuelType", table: "Vehicles",
        type: "TEXT", nullable: false, defaultValue: "Unknown");
            migrationBuilder.AddColumn<string>(name: "Transmission", table: "Vehicles",
                type: "TEXT", nullable: false, defaultValue: "Unknown");

            // Convert old data BEFORE IsDiesel is dropped
            //move the old values over before the old column is deleted
            migrationBuilder.Sql("UPDATE Vehicles SET FuelType = CASE WHEN IsDiesel = 1 THEN 'Diesel' ELSE 'Petrol' END;");
            migrationBuilder.Sql("UPDATE Vehicles SET DriveTerrain = CASE lower(DriveTerrain) WHEN '2wd' THEN 'TwoWheelDrive' WHEN '4wd' THEN 'FourWheelDrive' WHEN 'awd' THEN 'Awd' ELSE 'Unknown' END;");
            migrationBuilder.Sql("UPDATE Vehicles SET BootSpace = CASE lower(BootSpace) WHEN 'small' THEN 'Small' WHEN 'medium' THEN 'Medium' WHEN 'big' THEN 'Big' ELSE 'Unknown' END;");
            migrationBuilder.Sql("UPDATE Vehicles SET ACtype = CASE lower(ACtype) WHEN 'single' THEN 'Single' WHEN 'dual' THEN 'Dual' ELSE 'Unknown' END;");

            migrationBuilder.DropColumn(name: "IsDiesel", table: "Vehicles");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(name: "IsDiesel", table: "Vehicles",
         type: "INTEGER", nullable: false, defaultValue: false);

            // Hybrid can't be represented by the old bool, so it becomes false
            migrationBuilder.Sql("UPDATE Vehicles SET IsDiesel = CASE WHEN FuelType = 'Diesel' THEN 1 ELSE 0 END;");
            migrationBuilder.Sql("UPDATE Vehicles SET DriveTerrain = CASE DriveTerrain WHEN 'TwoWheelDrive' THEN '2wd' WHEN 'FourWheelDrive' THEN '4wd' WHEN 'Awd' THEN 'awd' ELSE '' END;");
            migrationBuilder.Sql("UPDATE Vehicles SET BootSpace = CASE BootSpace WHEN 'Unknown' THEN '' ELSE lower(BootSpace) END;");
            migrationBuilder.Sql("UPDATE Vehicles SET ACtype = CASE ACtype WHEN 'Unknown' THEN '' ELSE lower(ACtype) END;");

            migrationBuilder.DropColumn(name: "FuelType", table: "Vehicles");
            migrationBuilder.DropColumn(name: "Transmission", table: "Vehicles");
        }
    }
}
