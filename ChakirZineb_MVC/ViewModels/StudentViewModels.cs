namespace studentapp.Models.ViewModels
{
    public class StudentDashboardViewModel
    {
        public Student Student { get; set; } = new();
        public string AssignedClass { get; set; } = string.Empty;
    }

    public class TranscriptViewModel
    {
        public Student Student { get; set; } = new();
        public List<CourseGradeInfo> CourseGrades { get; set; } = new();
        public double GPA { get; set; }
    }

    public class CourseGradeInfo
    {
        public Course Course { get; set; } = new();
        public List<Grade> Grades { get; set; } = new();
        public double Average { get; set; }
    }

    public class StudentAttendanceViewModel
    {
        public Student Student { get; set; } = new();
        public List<Absence> Absences { get; set; } = new();
        public int TotalAbsences { get; set; }
    }

    public class StudentScheduleViewModel
    {
        public string AssignedClass { get; set; } = string.Empty;
        public List<Schedule> Schedules { get; set; } = new();
    }
}
