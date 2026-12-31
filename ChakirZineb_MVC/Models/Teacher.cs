namespace studentapp.Models
{
    public class Teacher
    {
        public int Id { get; set; }
        public string FirebaseDocId { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        
        /// <summary>
        /// The assigned subject name stored directly as a string (e.g., "CS101 - Intro to Algorithms")
        /// Works like Student.AssignedClass
        /// </summary>
        public string AssignedSubject { get; set; } = string.Empty;
        
        /// <summary>
        /// The classes assigned to this teacher (e.g., ["Licence 1 - Grp A", "Master 1 - Data"])
        /// Stored as comma-separated string for simplicity
        /// </summary>
        public string AssignedClasses { get; set; } = string.Empty;
        
        public string AccessCode { get; set; } = string.Empty;

        public string FullName => $"{FirstName} {LastName}";
        
        /// <summary>
        /// Helper to get classes as a list
        /// </summary>
        public List<string> GetAssignedClassesList() => 
            string.IsNullOrEmpty(AssignedClasses) 
                ? new List<string>() 
                : AssignedClasses.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        
        /// <summary>
        /// Helper to set classes from a list
        /// </summary>
        public void SetAssignedClassesList(List<string> classes) => 
            AssignedClasses = classes != null ? string.Join(", ", classes) : string.Empty;
    }
}
