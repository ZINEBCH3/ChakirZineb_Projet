using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace studentapp.Migrations
{
    /// <inheritdoc />
    public partial class CompleterEntites : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Seances_Enseignants_EnseignantId",
                table: "Seances");

            migrationBuilder.AlterColumn<int>(
                name: "EnseignantId",
                table: "Seances",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<string>(
                name: "Salle",
                table: "Seances",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "Coefficient",
                table: "Notes",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "Notes",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "Matieres",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "Credits",
                table: "Matieres",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "AccessCode",
                table: "Etudiants",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "Etudiants",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Matricule",
                table: "Etudiants",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "AccessCode",
                table: "Enseignants",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "AssignedSubject",
                table: "Enseignants",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "Enseignants",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "Nom",
                table: "Classes",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateTable(
                name: "ClasseMatieres",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClasseId = table.Column<int>(type: "int", nullable: false),
                    MatiereId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClasseMatieres", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClasseMatieres_Classes_ClasseId",
                        column: x => x.ClasseId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ClasseMatieres_Matieres_MatiereId",
                        column: x => x.MatiereId,
                        principalTable: "Matieres",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClasseMatieres_ClasseId",
                table: "ClasseMatieres",
                column: "ClasseId");

            migrationBuilder.CreateIndex(
                name: "IX_ClasseMatieres_MatiereId",
                table: "ClasseMatieres",
                column: "MatiereId");

            migrationBuilder.AddForeignKey(
                name: "FK_Seances_Enseignants_EnseignantId",
                table: "Seances",
                column: "EnseignantId",
                principalTable: "Enseignants",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Seances_Enseignants_EnseignantId",
                table: "Seances");

            migrationBuilder.DropTable(
                name: "ClasseMatieres");

            migrationBuilder.DropColumn(
                name: "Salle",
                table: "Seances");

            migrationBuilder.DropColumn(
                name: "Coefficient",
                table: "Notes");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "Notes");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "Matieres");

            migrationBuilder.DropColumn(
                name: "Credits",
                table: "Matieres");

            migrationBuilder.DropColumn(
                name: "AccessCode",
                table: "Etudiants");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "Etudiants");

            migrationBuilder.DropColumn(
                name: "Matricule",
                table: "Etudiants");

            migrationBuilder.DropColumn(
                name: "AccessCode",
                table: "Enseignants");

            migrationBuilder.DropColumn(
                name: "AssignedSubject",
                table: "Enseignants");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "Enseignants");

            migrationBuilder.AlterColumn<int>(
                name: "EnseignantId",
                table: "Seances",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Nom",
                table: "Classes",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AddForeignKey(
                name: "FK_Seances_Enseignants_EnseignantId",
                table: "Seances",
                column: "EnseignantId",
                principalTable: "Enseignants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
