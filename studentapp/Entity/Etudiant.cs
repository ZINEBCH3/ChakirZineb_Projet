namespace studentapp.Models.Entities;

public class Etudiant
{
    public int Id { get; set; }
    public string Nom { get; set; } = "";
    public string Prenom { get; set; } = "";
    public string Email { get; set; } = "";
    public string Matricule { get; set; } = "";
    public string AccessCode { get; set; } = "";
    public int ClasseId { get; set; }
    public Classe? Classe { get; set; }
    public List<Note> Notes { get; set; } = new();
    public List<Absence> Absences { get; set; } = new();
}