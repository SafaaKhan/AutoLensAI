using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoLensAI.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ApiKeys",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Key = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    ClientName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ClientEmail = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    MonthlyLimit = table.Column<int>(type: "int", nullable: false),
                    UsedThisMonth = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastUsedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApiKeys", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Sessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    VehicleRef = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ClientRef = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ClientIp = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TotalImages = table.Column<int>(type: "int", nullable: false),
                    AcceptedImages = table.Column<int>(type: "int", nullable: false),
                    RejectedImages = table.Column<int>(type: "int", nullable: false),
                    VinExtracted = table.Column<string>(type: "nvarchar(17)", maxLength: 17, nullable: true),
                    PlateExtracted = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    LivenessScore = table.Column<double>(type: "float", nullable: false),
                    DamageDetected = table.Column<bool>(type: "bit", nullable: false),
                    ReportPath = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    WebhookUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sessions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Images",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    Slot = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    StoragePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    MimeType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    HasExif = table.Column<bool>(type: "bit", nullable: false),
                    HasGps = table.Column<bool>(type: "bit", nullable: false),
                    CameraModel = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CapturedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Verdict = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsLivePhoto = table.Column<bool>(type: "bit", nullable: false),
                    IsVehicle = table.Column<bool>(type: "bit", nullable: false),
                    QualityScore = table.Column<int>(type: "int", nullable: false),
                    IsScreenshot = table.Column<bool>(type: "bit", nullable: false),
                    IsBlurry = table.Column<bool>(type: "bit", nullable: false),
                    DetectedView = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MatchesSlot = table.Column<bool>(type: "bit", nullable: false),
                    ViewConfidence = table.Column<int>(type: "int", nullable: false),
                    VinNumber = table.Column<string>(type: "nvarchar(17)", maxLength: 17, nullable: true),
                    VinConfidence = table.Column<int>(type: "int", nullable: false),
                    LicensePlate = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    PlateConfidence = table.Column<int>(type: "int", nullable: false),
                    PlateCountry = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    VehicleMake = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    VehicleModel = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    VehicleYear = table.Column<int>(type: "int", nullable: true),
                    VehicleColor = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    DamageDetected = table.Column<bool>(type: "bit", nullable: false),
                    DamageSeverity = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DamagedAreas = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RejectionReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    AnalysisNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AnalyzedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Images", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Images_Sessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "Sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "ApiKeys",
                columns: new[] { "Id", "ClientEmail", "ClientName", "CreatedAt", "IsActive", "Key", "LastUsedAt", "MonthlyLimit", "UsedThisMonth" },
                values: new object[] { 1, "demo@autolens.ai", "Demo Client", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "al_live_demo_key_12345", null, 9999, 0 });

            migrationBuilder.CreateIndex(
                name: "IX_ApiKeys_Key",
                table: "ApiKeys",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Images_SessionId",
                table: "Images",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_SessionCode",
                table: "Sessions",
                column: "SessionCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApiKeys");

            migrationBuilder.DropTable(
                name: "Images");

            migrationBuilder.DropTable(
                name: "Sessions");
        }
    }
}
