namespace studentapp.Models.Entities;

public class Absence
{
    public int Id { get; set; }
    public DateTime Date { get; set; }

    public int EtudiantId { get; set; }      // who ?
    public Etudiant? Etudiant { get; set; }

    public int MatiereId { get; set; }       // which subject ?
    public Matiere? Matiere { get; set; }
}