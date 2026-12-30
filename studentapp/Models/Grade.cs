namespace studentapp.Models
{
    public class Grade
    {
        public int Id { get; set; }
        public int StudentId { get; set; }
        public int CourseId { get; set; }
        public string Type { get; set; } = string.Empty; // "EXAM" or "TP"
        public double Value { get; set; }
        public int Coefficient { get; set; }
    }
}
