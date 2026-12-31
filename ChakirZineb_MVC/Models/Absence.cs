namespace studentapp.Models
{
    public class Absence
    {
        public int Id { get; set; }
        public int StudentId { get; set; }
        public string Date { get; set; } = string.Empty;
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
    }
}
