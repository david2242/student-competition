using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Workspace.Backend.Migrations
{
    /// <inheritdoc />
    public partial class AddSubjectsAndTeachers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Order matters: the lists exist and are filled before the old text columns are read and dropped.
            migrationBuilder.CreateTable(
                name: "Subjects",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Subjects", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Teachers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Teachers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CompetitionSubjects",
                columns: table => new
                {
                    CompetitionsId = table.Column<int>(type: "integer", nullable: false),
                    SubjectsId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetitionSubjects", x => new { x.CompetitionsId, x.SubjectsId });
                    table.ForeignKey(
                        name: "FK_CompetitionSubjects_Competitions_CompetitionsId",
                        column: x => x.CompetitionsId,
                        principalTable: "Competitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CompetitionSubjects_Subjects_SubjectsId",
                        column: x => x.SubjectsId,
                        principalTable: "Subjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CompetitionTeachers",
                columns: table => new
                {
                    CompetitionsId = table.Column<int>(type: "integer", nullable: false),
                    TeachersId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetitionTeachers", x => new { x.CompetitionsId, x.TeachersId });
                    table.ForeignKey(
                        name: "FK_CompetitionTeachers_Competitions_CompetitionsId",
                        column: x => x.CompetitionsId,
                        principalTable: "Competitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CompetitionTeachers_Teachers_TeachersId",
                        column: x => x.TeachersId,
                        principalTable: "Teachers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionSubjects_SubjectsId",
                table: "CompetitionSubjects",
                column: "SubjectsId");

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionTeachers_TeachersId",
                table: "CompetitionTeachers",
                column: "TeachersId");

            // The starting lists: what the editor offered until now (frontend subjects.ts / teachers.ts).
            migrationBuilder.Sql(@"
                INSERT INTO ""Subjects"" (""Name"", ""IsArchived"") VALUES
                    ('Állampolgári ismeretek', FALSE),
                    ('Angol nyelv', FALSE),
                    ('Biológia', FALSE),
                    ('Digitális kultúra', FALSE),
                    ('Dráma és színház', FALSE),
                    ('Ének - zene', FALSE),
                    ('Etika', FALSE),
                    ('Etika / Hit - és erkölcstan', FALSE),
                    ('Fizika', FALSE),
                    ('Földrajz', FALSE),
                    ('Francia nyelv', FALSE),
                    ('Hon - és népismeret', FALSE),
                    ('Honvédelmi ismeretek', FALSE),
                    ('Irodalom', FALSE),
                    ('Kémia', FALSE),
                    ('Magyar nyelv és irodalom', FALSE),
                    ('Magyar nyelvtan', FALSE),
                    ('Matematika', FALSE),
                    ('Mozgóképkultúra és médiaismeret', FALSE),
                    ('Művészetek', FALSE),
                    ('Német nyelv', FALSE),
                    ('Olasz nyelv', FALSE),
                    ('Orosz nyelv', FALSE),
                    ('Rajz', FALSE),
                    ('Spanyol nyelv', FALSE),
                    ('Technika, életvitel és gyakorlat', FALSE),
                    ('Természettudomány', FALSE),
                    ('Testnevelés', FALSE),
                    ('Történelem', FALSE);");

            migrationBuilder.Sql(@"
                INSERT INTO ""Teachers"" (""Name"", ""IsArchived"") VALUES
                    ('Albert Judit', FALSE),
                    ('Barabás Irén', FALSE),
                    ('Bodóné Mező Éva', FALSE),
                    ('Boga Ibolya', FALSE),
                    ('Bögyösné Lustyik Csilla', FALSE),
                    ('Czuppon Ádám', FALSE),
                    ('Dombi Zoltánné', FALSE),
                    ('Gráczer László', FALSE),
                    ('Horváth István', FALSE),
                    ('Horváthné Szabó Judit', FALSE),
                    ('Huszár Károly', FALSE),
                    ('Király Lászlóné', FALSE),
                    ('Kiszlné Simon Andrea', FALSE),
                    ('Lábár Dániel', FALSE),
                    ('Leszkovszki Anna', FALSE),
                    ('Lovászné Tóbel Katalin', FALSE),
                    ('Már Nóra', FALSE),
                    ('Müller Csaba', FALSE),
                    ('Nagyné Mozbauer Piroska', FALSE),
                    ('Müller Viktória', FALSE),
                    ('Novák Kovács Zsolt', FALSE),
                    ('Oszláncziné Baráczki Mária', FALSE),
                    ('Pap Bence', FALSE),
                    ('Parnicsán Alice', FALSE),
                    ('Schmidt Loránd', FALSE),
                    ('Szagri Miklós', FALSE),
                    ('Szőnyegi Csilla', FALSE),
                    ('Takács Sándor', FALSE),
                    ('Tölösi József János', FALSE),
                    ('Tósoki Anita', FALSE),
                    ('Tóth Gabriella', FALSE),
                    ('Vámosiné Biber Mária', FALSE);");

            // One name, one entry: case and extra spaces do not make a new one (the service checks it too).
            // Old names are normalized like ReferenceItemRules.NormalizeName: spaces collapsed, then trimmed.
            migrationBuilder.Sql(@"CREATE UNIQUE INDEX ""IX_Subjects_Name_Lower"" ON ""Subjects"" (lower(""Name""));");
            migrationBuilder.Sql(@"CREATE UNIQUE INDEX ""IX_Teachers_Name_Lower"" ON ""Teachers"" (lower(""Name""));");

            // Existing records (test data on ref; prod is empty): names not on the lists become archived
            // entries, so every record still points at something and nothing fails.
            migrationBuilder.Sql(@"
                INSERT INTO ""Subjects"" (""Name"", ""IsArchived"")
                SELECT DISTINCT ON (lower(btrim(regexp_replace(s, '\s+', ' ', 'g')))) btrim(regexp_replace(s, '\s+', ' ', 'g')), TRUE
                FROM ""Competitions"", unnest(""Subject"") AS s
                WHERE btrim(regexp_replace(s, '\s+', ' ', 'g')) <> ''
                  AND NOT EXISTS (SELECT 1 FROM ""Subjects"" x WHERE lower(x.""Name"") = lower(btrim(regexp_replace(s, '\s+', ' ', 'g'))));

                INSERT INTO ""Teachers"" (""Name"", ""IsArchived"")
                SELECT DISTINCT ON (lower(n)) n, TRUE
                FROM (
                    SELECT btrim(regexp_replace(t, '\s+', ' ', 'g')) AS n FROM ""Competitions"", unnest(""Teacher"") AS t
                    UNION ALL
                    SELECT btrim(regexp_replace(""Teacher"", '\s+', ' ', 'g')) FROM ""LanguageExams""
                ) names
                WHERE n <> ''
                  AND NOT EXISTS (SELECT 1 FROM ""Teachers"" x WHERE lower(x.""Name"") = lower(n));

                INSERT INTO ""CompetitionSubjects"" (""CompetitionsId"", ""SubjectsId"")
                SELECT DISTINCT c.""Id"", x.""Id""
                FROM ""Competitions"" c, unnest(c.""Subject"") AS s
                JOIN ""Subjects"" x ON lower(x.""Name"") = lower(btrim(regexp_replace(s, '\s+', ' ', 'g')));

                INSERT INTO ""CompetitionTeachers"" (""CompetitionsId"", ""TeachersId"")
                SELECT DISTINCT c.""Id"", x.""Id""
                FROM ""Competitions"" c, unnest(c.""Teacher"") AS t
                JOIN ""Teachers"" x ON lower(x.""Name"") = lower(btrim(regexp_replace(t, '\s+', ' ', 'g')));
            ");

            // A language exam without a teacher name gets a placeholder (archived), as the column is required.
            migrationBuilder.AddColumn<int>(
                name: "TeacherId",
                table: "LanguageExams",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql(@"
                UPDATE ""LanguageExams"" e SET ""TeacherId"" = x.""Id""
                FROM ""Teachers"" x WHERE lower(x.""Name"") = lower(btrim(regexp_replace(e.""Teacher"", '\s+', ' ', 'g')));

                INSERT INTO ""Teachers"" (""Name"", ""IsArchived"")
                SELECT 'Ismeretlen tanár', TRUE
                WHERE EXISTS (SELECT 1 FROM ""LanguageExams"" WHERE ""TeacherId"" IS NULL)
                  AND NOT EXISTS (SELECT 1 FROM ""Teachers"" WHERE lower(""Name"") = 'ismeretlen tanár');

                UPDATE ""LanguageExams"" SET ""TeacherId"" = (SELECT ""Id"" FROM ""Teachers"" WHERE lower(""Name"") = 'ismeretlen tanár')
                WHERE ""TeacherId"" IS NULL;
            ");

            migrationBuilder.AlterColumn<int>(
                name: "TeacherId",
                table: "LanguageExams",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_LanguageExams_TeacherId",
                table: "LanguageExams",
                column: "TeacherId");

            migrationBuilder.AddForeignKey(
                name: "FK_LanguageExams_Teachers_TeacherId",
                table: "LanguageExams",
                column: "TeacherId",
                principalTable: "Teachers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.DropColumn(
                name: "Teacher",
                table: "LanguageExams");

            migrationBuilder.DropColumn(
                name: "Subject",
                table: "Competitions");

            migrationBuilder.DropColumn(
                name: "Teacher",
                table: "Competitions");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LanguageExams_Teachers_TeacherId",
                table: "LanguageExams");

            migrationBuilder.DropTable(
                name: "CompetitionSubjects");

            migrationBuilder.DropTable(
                name: "CompetitionTeachers");

            migrationBuilder.DropTable(
                name: "Subjects");

            migrationBuilder.DropTable(
                name: "Teachers");

            migrationBuilder.DropIndex(
                name: "IX_LanguageExams_TeacherId",
                table: "LanguageExams");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "LanguageExams");

            migrationBuilder.AddColumn<string>(
                name: "Teacher",
                table: "LanguageExams",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string[]>(
                name: "Subject",
                table: "Competitions",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);

            migrationBuilder.AddColumn<string[]>(
                name: "Teacher",
                table: "Competitions",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);
        }
    }
}
