namespace studentapp.Models.Entities;

public class Matiere
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Titre { get; set; } = "";
    public int Credits { get; set; }
    public int Coefficient { get; set; }
    public List<Note> Notes { get; set; } = new();
    public List<Absence> Absences { get; set; } = new();
}