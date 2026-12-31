namespace studentapp.Models
{
    public class Course
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int Credits { get; set; }
        
        /// <summary>
        /// The coefficient/weight of this course for GPA calculation
        /// Higher coefficient means more impact on the final average
        /// </summary>
        public int Coefficient { get; set; } = 1;
    }
}
