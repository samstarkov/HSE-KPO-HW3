using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FileAnalysisService.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "file_analysis");

            migrationBuilder.CreateTable(
                name: "analysis_results",
                schema: "file_analysis",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    file_id = table.Column<Guid>(type: "uuid", nullable: false),
                    paragraph_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    word_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    character_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    analysis_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_analysis_results", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "comparison_results",
                schema: "file_analysis",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    file_id_1 = table.Column<Guid>(type: "uuid", nullable: false),
                    file_id_2 = table.Column<Guid>(type: "uuid", nullable: false),
                    similarity_percentage = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    is_plagiarism = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    comparison_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    algorithm_used = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "cosine_similarity")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_comparison_results", x => x.id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "analysis_results",
                schema: "file_analysis");

            migrationBuilder.DropTable(
                name: "comparison_results",
                schema: "file_analysis");
        }
    }
}
