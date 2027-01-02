namespace studentapp.Models.Entities;

public class MessageChat
{
    public int Id { get; set; }
    public string Utilisateur { get; set; } = "";
    public string Question { get; set; } = "";
    public string Reponse { get; set; } = "";
    public DateTime Date { get; set; } = DateTime.Now;
}