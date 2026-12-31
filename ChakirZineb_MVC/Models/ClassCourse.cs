namespace studentapp.Models
{
    /// <summary>
    /// Represents the mapping between a class and the courses/subjects available for that class
    /// </summary>
    public class ClassCourse
    {
        public int Id { get; set; }
        public string ClassName { get; set; } = string.Empty;
        public int CourseId { get; set; }
        
        // Navigation property
        public Course? Course { get; set; }
    }
}
