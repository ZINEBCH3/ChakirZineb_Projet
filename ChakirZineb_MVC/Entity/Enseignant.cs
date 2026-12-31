namespace studentapp.Models.Entities;

public class Enseignant
{
    public int Id { get; set; }
    public string Nom { get; set; } = "";
    public string Prenom { get; set; } = "";
    public string Email { get; set; } = "";
    public string AccessCode { get; set; } = "";
    public string AssignedSubject { get; set; } = "";
    public List<Classe> Classes { get; set; } = new();
}