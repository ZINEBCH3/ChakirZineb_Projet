using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace studentapp.Migrations
{
    /// <inheritdoc />
    public partial class AjoutRelationNN : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Classes_Enseignants_EnseignantId",
                table: "Classes");

            migrationBuilder.DropIndex(
                name: "IX_Classes_EnseignantId",
                table: "Classes");

            migrationBuilder.DropColumn(
                name: "EnseignantId",
                table: "Classes");

            migrationBuilder.CreateTable(
                name: "ClasseEnseignant",
                columns: table => new
                {
                    ClassesId = table.Column<int>(type: "int", nullable: false),
                    EnseignantsId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClasseEnseignant", x => new { x.ClassesId, x.EnseignantsId });
                    table.ForeignKey(
                        name: "FK_ClasseEnseignant_Classes_ClassesId",
                        column: x => x.ClassesId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ClasseEnseignant_Enseignants_EnseignantsId",
                        column: x => x.EnseignantsId,
                        principalTable: "Enseignants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClasseEnseignant_EnseignantsId",
                table: "ClasseEnseignant",
                column: "EnseignantsId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClasseEnseignant");

            migrationBuilder.AddColumn<int>(
                name: "EnseignantId",
                table: "Classes",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Classes_EnseignantId",
                table: "Classes",
                column: "EnseignantId");

            migrationBuilder.AddForeignKey(
                name: "FK_Classes_Enseignants_EnseignantId",
                table: "Classes",
                column: "EnseignantId",
                principalTable: "Enseignants",
                principalColumn: "Id");
        }
    }
}
