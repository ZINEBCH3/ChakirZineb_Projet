using Microsoft.EntityFrameworkCore;
using studentapp.Models.Entities;

namespace studentapp.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<Classe> Classes { get; set; }
    public DbSet<Etudiant> Etudiants { get; set; }
    public DbSet<Enseignant> Enseignants { get; set; }
    public DbSet<Matiere> Matieres { get; set; }
    public DbSet<Note> Notes { get; set; }
    public DbSet<Absence> Absences { get; set; }
    public DbSet<Seance> Seances { get; set; }
    public DbSet<ClasseMatiere> ClasseMatieres { get; set; }
    public DbSet<MessageChat> Messages { get; set; }
}
