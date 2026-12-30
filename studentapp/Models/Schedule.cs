namespace studentapp.Models
{
    public class Schedule
    {
        public int Id { get; set; }
        public string FirebaseDocId { get; set; } = string.Empty; // Firestore document ID for deletion
        public int CourseId { get; set; }
        public Course? Course { get; set; }
        public string Day { get; set; } = string.Empty;
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
        public string Room { get; set; } = string.Empty;
        public string ClassName { get; set; } = string.Empty;
    }
}
