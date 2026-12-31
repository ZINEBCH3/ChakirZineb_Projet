using System.ComponentModel.DataAnnotations;
namespace studentapp.Models.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalStudents { get; set; }
        public int TotalTeachers { get; set; }
        public int ScheduledClasses { get; set; }
    }

    public class UserManagementViewModel
    {
        public List<Student> Students { get; set; } = new();
        public List<Teacher> Teachers { get; set; } = new();
        public List<Course> Courses { get; set; } = new();
        public List<string> Classes { get; set; } = new();
        public Student? EditingStudent { get; set; }
        public Teacher? EditingTeacher { get; set; }
        
        /// <summary>
        /// Class to courses mapping for filtering subjects by class
        /// </summary>
        public Dictionary<string, List<Course>> ClassCourses { get; set; } = new();
    }

    public class CreateUserViewModel
    {
        public string UserType { get; set; } = "STUDENT";
        [Required, StringLength(50, MinimumLength = 2)]
        public string FirstName { get; set; } = string.Empty;

        [Required, StringLength(50, MinimumLength = 2)]
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Matricule { get; set; } = string.Empty;
        public string AssignedClass { get; set; } = string.Empty;


       
        /// <summary>
        /// The assigned subject name as a string (e.g., "CS101 - Intro to Algorithms")
        /// Kept for backward compatibility; prefer using TeacherAssignedSubjects when assigning multiple
        /// </summary>
        public string AssignedSubject { get; set; } = string.Empty;
        
        /// <summary>
        /// The subjects assigned to a teacher (multiple selection)
        /// </summary>
        public List<string> TeacherAssignedSubjects { get; set; } = new();
        
        /// <summary>
        /// The classes assigned to a teacher (multiple selection)
        /// </summary>
        public List<string> TeacherAssignedClasses { get; set; } = new();
        
        public int? EditingId { get; set; }
    }

    public class ScheduleManagementViewModel
    {
        public List<Schedule> Schedules { get; set; } = new();
        public List<Teacher> Teachers { get; set; } = new();
        public List<Course> Courses { get; set; } = new();
        public List<string> Classes { get; set; } = new();
        public string ViewMode { get; set; } = "CLASS";
        public string SelectedClass { get; set; } = string.Empty;
        public int? SelectedTeacherId { get; set; }
        
        /// <summary>
        /// Courses available for the selected class
        /// </summary>
        public List<Course> ClassCourses { get; set; } = new();
    }

    public class CreateScheduleViewModel
    {
        public string Day { get; set; } = "Monday";
        public string StartTime { get; set; } = "08:00";
        public string EndTime { get; set; } = "10:00";
        public int CourseId { get; set; }
        public string TargetClass { get; set; } = string.Empty;
        public string Room { get; set; } = string.Empty;
        public string ViewMode { get; set; } = "CLASS";
        public int? TeacherId { get; set; }
    }
}
