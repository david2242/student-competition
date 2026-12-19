using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workspace.Backend.Migrations
{
    /// <inheritdoc />
    public partial class AddClassToLanguageExams : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ClassLetter",
                table: "LanguageExams",
                type: "character varying(1)",
                maxLength: 1,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ClassYear",
                table: "LanguageExams",
                type: "integer",
                nullable: true);

            // Backfill existing exams from the student's competition participation in the same
            // school year (Sep 1 - Aug 31), taking the most recent one if there are several.
            migrationBuilder.Sql(@"
                UPDATE ""LanguageExams"" le
                SET ""ClassYear"" = src.""ClassYear"", ""ClassLetter"" = src.""ClassLetter""
                FROM (
                    SELECT DISTINCT ON (le2.""Id"") le2.""Id"" AS ""ExamId"", cp.""ClassYear"", cp.""ClassLetter""
                    FROM ""LanguageExams"" le2
                    JOIN ""CompetitionParticipants"" cp ON cp.""StudentId"" = le2.""StudentId""
                    WHERE cp.""SchoolYear"" = CASE WHEN EXTRACT(MONTH FROM le2.""Date"") >= 9
                                                  THEN EXTRACT(YEAR FROM le2.""Date"")
                                                  ELSE EXTRACT(YEAR FROM le2.""Date"") - 1 END
                    ORDER BY le2.""Id"", cp.""CreatedAt"" DESC
                ) src
                WHERE le.""Id"" = src.""ExamId"";
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ClassLetter",
                table: "LanguageExams");

            migrationBuilder.DropColumn(
                name: "ClassYear",
                table: "LanguageExams");
        }
    }
}
