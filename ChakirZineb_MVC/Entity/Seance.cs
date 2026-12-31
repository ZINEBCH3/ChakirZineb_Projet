namespace studentapp.Models.Entities;

public class Seance
{
    public int Id { get; set; }
    public DayOfWeek Jour { get; set; }
    public TimeSpan HeureDebut { get; set; }
    public TimeSpan HeureFin { get; set; }
    public string Salle { get; set; } = "";

    public int ClasseId { get; set; }
    public Classe? Classe { get; set; }

    public int MatiereId { get; set; }
    public Matiere? Matiere { get; set; }

    public int? EnseignantId { get; set; }
    public Enseignant? Enseignant { get; set; }
}