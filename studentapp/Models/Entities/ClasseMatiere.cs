namespace studentapp.Models.Entities;

public class ClasseMatiere
{
    public int Id { get; set; }
    public int ClasseId { get; set; }
    public Classe? Classe { get; set; }
    public int MatiereId { get; set; }
    public Matiere? Matiere { get; set; }
}