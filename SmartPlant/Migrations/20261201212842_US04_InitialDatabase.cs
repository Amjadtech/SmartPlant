using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartPlant.Migrations
{
    /// <inheritdoc />
    public partial class US04_InitialDatabase : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DeviceStatuses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IsWaterTankEmpty = table.Column<bool>(type: "bit", nullable: false),
                    IsPumpRunning = table.Column<bool>(type: "bit", nullable: false),
                    IsGrowLightOn = table.Column<bool>(type: "bit", nullable: false),
                    IsSoilSensorConnected = table.Column<bool>(type: "bit", nullable: false),
                    IsLightSensorConnected = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeviceStatuses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Plants",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExternalPlantId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ScientificName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ImageUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    WateringNeeds = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LightNeeds = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CareDescription = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Plants", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SensorReadings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SensorType = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<double>(type: "float", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SensorReadings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PlantSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PlantId = table.Column<int>(type: "int", nullable: false),
                    MinSoilMoisturePercent = table.Column<double>(type: "float", nullable: false),
                    MinLightLevelLux = table.Column<double>(type: "float", nullable: false),
                    MaxLightLevelLux = table.Column<double>(type: "float", nullable: false),
                    WateringDurationSeconds = table.Column<int>(type: "int", nullable: false),
                    WateringCooldownMinutes = table.Column<int>(type: "int", nullable: false),
                    IsAutomaticWateringEnabled = table.Column<bool>(type: "bit", nullable: false),
                    IsAutomaticLightEnabled = table.Column<bool>(type: "bit", nullable: false),
                    IsMoistureThresholdManuallySet = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlantSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlantSettings_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "Plants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "WateringCommands",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PlantId = table.Column<int>(type: "int", nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DurationSeconds = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WateringCommands", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WateringCommands_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "Plants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "WateringEvents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PlantId = table.Column<int>(type: "int", nullable: false),
                    WateredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DurationSeconds = table.Column<int>(type: "int", nullable: false),
                    WateringType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CommandId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WateringEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WateringEvents_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "Plants",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_WateringEvents_WateringCommands_CommandId",
                        column: x => x.CommandId,
                        principalTable: "WateringCommands",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_DeviceStatuses_UpdatedAt",
                table: "DeviceStatuses",
                column: "UpdatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Plants_IsActive",
                table: "Plants",
                column: "IsActive",
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_PlantSettings_PlantId",
                table: "PlantSettings",
                column: "PlantId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SensorReadings_SensorType_RecordedAt",
                table: "SensorReadings",
                columns: new[] { "SensorType", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_WateringCommands_PlantId",
                table: "WateringCommands",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_WateringCommands_Status_RequestedAt",
                table: "WateringCommands",
                columns: new[] { "Status", "RequestedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_WateringEvents_CommandId",
                table: "WateringEvents",
                column: "CommandId",
                unique: true,
                filter: "[CommandId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_WateringEvents_PlantId_WateredAt",
                table: "WateringEvents",
                columns: new[] { "PlantId", "WateredAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DeviceStatuses");

            migrationBuilder.DropTable(
                name: "PlantSettings");

            migrationBuilder.DropTable(
                name: "SensorReadings");

            migrationBuilder.DropTable(
                name: "WateringEvents");

            migrationBuilder.DropTable(
                name: "WateringCommands");

            migrationBuilder.DropTable(
                name: "Plants");
        }
    }
}
