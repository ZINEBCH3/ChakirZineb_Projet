namespace studentapp.Models.ViewModels
{
    public class GradebookViewModel
    {
        public List<Student> Students { get; set; } = new();
        public List<Course> Courses { get; set; } = new();
        public int SelectedCourseId { get; set; }
        public Dictionary<int, List<Grade>> StudentGrades { get; set; } = new();
        
        /// <summary>
        /// The teacher's assigned subject (e.g., "CS101 - Intro to Algorithms")
        /// </summary>
        public string AssignedSubject { get; set; } = string.Empty;
        
        /// <summary>
        /// The teacher's assigned classes
        /// </summary>
        public List<string> AssignedClasses { get; set; } = new();
        
        /// <summary>
        /// The currently selected class for grading
        /// </summary>
        public string SelectedClass { get; set; } = string.Empty;
    }

    public class GradeEntryViewModel
    {
        public int StudentId { get; set; }
        public int CourseId { get; set; }
        public double? ExamGrade { get; set; }
        public double? TpGrade { get; set; }
    }

    public class AttendanceViewModel
    {
        public List<Student> Students { get; set; } = new();
        public List<string> Classes { get; set; } = new();
        public string SelectedClass { get; set; } = string.Empty;
        public string SelectedDate { get; set; } = string.Empty;
        public string SubjectTitle { get; set; } = string.Empty;
        public int SubjectId { get; set; }
        public List<int> AbsentStudentIds { get; set; } = new();
    }
}
