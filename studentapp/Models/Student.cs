namespace studentapp.Models
{
    public class Student
    {
        public int Id { get; set; }
        public string FirebaseDocId { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Matricule { get; set; } = string.Empty;
        public string AssignedClass { get; set; } = string.Empty;
        public string AccessCode { get; set; } = string.Empty;

        public string FullName => $"{FirstName} {LastName}";
    }
}
