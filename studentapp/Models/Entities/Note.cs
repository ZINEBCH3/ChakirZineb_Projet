namespace studentapp.Models.Entities;

public class Note
{
    public int Id { get; set; }
    public double Valeur { get; set; }       // note sur 20

    public int EtudiantId { get; set; }      // à qui ?
    public Etudiant? Etudiant { get; set; }

    public int MatiereId { get; set; }       // en quelle matière ?
    public Matiere? Matiere { get; set; }
    public string Type { get; set; } = "";
    public int Coefficient { get; set; }
}