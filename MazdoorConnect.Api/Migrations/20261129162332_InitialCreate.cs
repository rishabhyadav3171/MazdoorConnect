using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MazdoorConnect.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Skills",
                columns: table => new
                {
                    SkillId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NameHindi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NameEnglish = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IconName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Skills", x => x.SkillId);
                });

            migrationBuilder.InsertData(
                table: "Skills",
                columns: new[] { "SkillId", "IconName", "NameEnglish", "NameHindi" },
                values: new object[,]
                {
                    { 1, "Construction", "Mason", "मिस्त्री" },
                    { 2, "FormatPaint", "Painter", "पेंटर" },
                    { 3, "ElectricalServices", "Electrician", "बिजली वाले" },
                    { 4, "Plumbing", "Plumber", "प्लंबर" },
                    { 5, "Engineering", "Helper", "हेल्पर" },
                    { 6, "GridView", "Tiler", "टाइल वाले" },
                    { 7, "Handyman", "Carpenter", "कारपेंटर" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Skills");
        }
    }
}
