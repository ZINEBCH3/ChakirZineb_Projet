namespace studentapp.Models
{
    public enum UserRole
    {
        Admin,
        Teacher,
        Student
    }

    public class LoginViewModel
    {
        public string AccessCode { get; set; } = string.Empty;
        public string LoginType { get; set; } = string.Empty; // "ADMIN", "TEACHER", "STUDENT"
    }

    public class UserSession
    {
        public int? UserId { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public UserRole Role { get; set; }
        
        /// <summary>
        /// The assigned subject name as a string (e.g., "CS101 - Intro to Algorithms")
        /// Works like AssignedClass for students
        /// </summary>
        public string? AssignedSubject { get; set; }
        
        /// <summary>
        /// For students: single assigned class
        /// </summary>
        public string? AssignedClass { get; set; }
        
        /// <summary>
        /// For teachers: comma-separated list of assigned classes
        /// </summary>
        public string? AssignedClasses { get; set; }

        public string FullName => $"{FirstName} {LastName}";
        public string Initials => $"{FirstName?.FirstOrDefault()}{LastName?.FirstOrDefault()}";
    }
}
