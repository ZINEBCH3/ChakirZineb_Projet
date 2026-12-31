using System.ComponentModel.DataAnnotations;

namespace studentapp.Models.Entities;

public class Classe
{
    public int Id { get; set; }
    [Required, StringLength(50)]
    public string Nom { get; set; } = "";
    public List<Etudiant> Etudiants { get; set; } = new();
    public List<Enseignant> Enseignants { get; set; } = new();
}