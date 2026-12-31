using studentapp.Models;

namespace studentapp.Services
{
    public interface ISchoolDataService
    {
        // Classes
        List<string> GetClasses();

        // Courses
        List<Course> GetCourses();
        Course? GetCourse(int id);
        
        // Class-Course Mappings
        List<ClassCourse> GetClassCourses();
        List<Course> GetCoursesByClass(string className);
        List<string> GetClassesByCourse(int courseId);
        void AddClassCourse(string className, int courseId);
        void RemoveClassCourse(string className, int courseId);
        bool IsCoursInClass(int courseId, string className);

        // Students
        List<Student> GetStudents();
        Student? GetStudent(int id);
        Student? GetStudentByAccessCode(string accessCode);
        Student AddStudent(Student student);
        void UpdateStudent(Student student);
        void DeleteStudent(int id);

        // Teachers
        List<Teacher> GetTeachers();
        Teacher? GetTeacher(int id);
        Teacher? GetTeacherByAccessCode(string accessCode);
        Teacher AddTeacher(Teacher teacher);
        void UpdateTeacher(Teacher teacher);
        void DeleteTeacher(int id);

        // Schedules
        List<Schedule> GetSchedules();
        List<Schedule> GetSchedulesByClass(string className);
        List<Schedule> GetSchedulesByCourse(int courseId);
        Schedule AddSchedule(Schedule schedule);
        void DeleteSchedule(int id);

        // Grades
        List<Grade> GetGrades(int studentId, int courseId);
        void SaveGrades(int studentId, int courseId, double? examGrade, double? tpGrade);
        Dictionary<int, List<Grade>> GetAllGradesForStudent(int studentId);

        // Absences
        List<Absence> GetAbsences();
        List<Absence> GetAbsencesByStudent(int studentId);
        void ToggleAbsence(int studentId, string date, int courseId, string courseName);

        // Utilities
        string GenerateAccessCode(string type);
    }

    public class SchoolDataService : ISchoolDataService
    {
        private static readonly List<string> _classes = new()
        {
            "Licence 1 - Grp A", "Licence 1 - Grp B", "Master 1 - Data", "Master 2 - AI"
        };

        private static readonly List<Course> _courses = new()
        {
            new Course { Id = 1, Code = "CS101", Title = "Intro to Algorithms", Credits = 4, Coefficient = 3 },
            new Course { Id = 2, Code = "MAT201", Title = "Advanced Calculus", Credits = 3, Coefficient = 2 },
            new Course { Id = 3, Code = "PHY102", Title = "Physics II", Credits = 3, Coefficient = 2 },
            new Course { Id = 4, Code = "ENG105", Title = "Technical Writing", Credits = 2, Coefficient = 1 },
            new Course { Id = 5, Code = "DB301", Title = "Database Systems", Credits = 3, Coefficient = 3 },
            new Course { Id = 6, Code = "AI401", Title = "Artificial Intelligence", Credits = 4, Coefficient = 4 }
        };

        // Default class-course mappings - each class has specific subjects
        private static readonly List<ClassCourse> _classCourses = new()
        {
            // Licence 1 - Grp A: Basic courses
            new ClassCourse { Id = 1, ClassName = "Licence 1 - Grp A", CourseId = 1 }, // Intro to Algorithms
            new ClassCourse { Id = 2, ClassName = "Licence 1 - Grp A", CourseId = 2 }, // Advanced Calculus
            new ClassCourse { Id = 3, ClassName = "Licence 1 - Grp A", CourseId = 3 }, // Physics II
            new ClassCourse { Id = 4, ClassName = "Licence 1 - Grp A", CourseId = 4 }, // Technical Writing
            
            // Licence 1 - Grp B: Basic courses
            new ClassCourse { Id = 5, ClassName = "Licence 1 - Grp B", CourseId = 1 }, // Intro to Algorithms
            new ClassCourse { Id = 6, ClassName = "Licence 1 - Grp B", CourseId = 2 }, // Advanced Calculus
            new ClassCourse { Id = 7, ClassName = "Licence 1 - Grp B", CourseId = 3 }, // Physics II
            new ClassCourse { Id = 8, ClassName = "Licence 1 - Grp B", CourseId = 4 }, // Technical Writing
            
            // Master 1 - Data: Advanced courses
            new ClassCourse { Id = 9, ClassName = "Master 1 - Data", CourseId = 1 },  // Intro to Algorithms
            new ClassCourse { Id = 10, ClassName = "Master 1 - Data", CourseId = 5 }, // Database Systems
            new ClassCourse { Id = 11, ClassName = "Master 1 - Data", CourseId = 6 }, // Artificial Intelligence
            
            // Master 2 - AI: AI-focused courses
            new ClassCourse { Id = 12, ClassName = "Master 2 - AI", CourseId = 1 },   // Intro to Algorithms
            new ClassCourse { Id = 13, ClassName = "Master 2 - AI", CourseId = 5 },   // Database Systems
            new ClassCourse { Id = 14, ClassName = "Master 2 - AI", CourseId = 6 }    // Artificial Intelligence
        };

        private static readonly List<Student> _students = new()
        {
            // Seed students for testing
            new Student { Id = 1, FirstName = "Alice", LastName = "Dupont", Email = "alice@school.com", Matricule = "2024-001", AssignedClass = "Licence 1 - Grp A", AccessCode = "S-1001" },
            new Student { Id = 2, FirstName = "Bob", LastName = "Martin", Email = "bob@school.com", Matricule = "2024-002", AssignedClass = "Licence 1 - Grp A", AccessCode = "S-1002" },
            new Student { Id = 3, FirstName = "Claire", LastName = "Bernard", Email = "claire@school.com", Matricule = "2024-003", AssignedClass = "Licence 1 - Grp A", AccessCode = "S-1003" },
            new Student { Id = 4, FirstName = "David", LastName = "Petit", Email = "david@school.com", Matricule = "2024-004", AssignedClass = "Licence 1 - Grp B", AccessCode = "S-1004" },
            new Student { Id = 5, FirstName = "Emma", LastName = "Leroy", Email = "emma@school.com", Matricule = "2024-005", AssignedClass = "Licence 1 - Grp B", AccessCode = "S-1005" },
            new Student { Id = 6, FirstName = "François", LastName = "Moreau", Email = "francois@school.com", Matricule = "2024-006", AssignedClass = "Master 1 - Data", AccessCode = "S-1006" },
            new Student { Id = 7, FirstName = "Gabrielle", LastName = "Simon", Email = "gabrielle@school.com", Matricule = "2024-007", AssignedClass = "Master 1 - Data", AccessCode = "S-1007" },
            new Student { Id = 8, FirstName = "Hugo", LastName = "Laurent", Email = "hugo@school.com", Matricule = "2024-008", AssignedClass = "Master 2 - AI", AccessCode = "S-1008" },
            new Student { Id = 9, FirstName = "Isabelle", LastName = "Michel", Email = "isabelle@school.com", Matricule = "2024-009", AssignedClass = "Master 2 - AI", AccessCode = "S-1009" },
            new Student { Id = 10, FirstName = "Jules", LastName = "Garcia", Email = "jules@school.com", Matricule = "2024-010", AssignedClass = "Master 2 - AI", AccessCode = "S-1010" }
        };
        
        private static readonly List<Teacher> _teachers = new()
        {
            // Seed teachers for testing
            new Teacher { Id = 11, FirstName = "Prof", LastName = "Algorithm", Email = "algo@school.com", AssignedSubject = "CS101 - Intro to Algorithms", AssignedClasses = "Licence 1 - Grp A, Licence 1 - Grp B", AccessCode = "T-2001" },
            new Teacher { Id = 12, FirstName = "Dr", LastName = "Database", Email = "db@school.com", AssignedSubject = "DB301 - Database Systems", AssignedClasses = "Master 1 - Data, Master 2 - AI", AccessCode = "T-2002" },
            new Teacher { Id = 13, FirstName = "Prof", LastName = "Physics", Email = "physics@school.com", AssignedSubject = "PHY102 - Physics II", AssignedClasses = "Licence 1 - Grp A, Licence 1 - Grp B", AccessCode = "T-2003" }
        };

        private static readonly List<Schedule> _schedules = new();
        private static readonly List<Grade> _grades = new();
        private static readonly List<Absence> _absences = new();
        private static int _nextId = 100; // Start higher to avoid conflicts with predefined IDs
        private static readonly Random _random = new();

        // Classes
        public List<string> GetClasses() => _classes.ToList();

        // Courses
        public List<Course> GetCourses() => _courses.ToList();
        public Course? GetCourse(int id) => _courses.FirstOrDefault(c => c.Id == id);

        // Class-Course Mappings
        public List<ClassCourse> GetClassCourses()
        {
            var result = _classCourses.ToList();
            foreach (var cc in result)
            {
                cc.Course = GetCourse(cc.CourseId);
            }
            return result;
        }

        public List<Course> GetCoursesByClass(string className)
        {
            var courseIds = _classCourses
                .Where(cc => cc.ClassName == className)
                .Select(cc => cc.CourseId)
                .ToList();
            
            return _courses.Where(c => courseIds.Contains(c.Id)).ToList();
        }

        public List<string> GetClassesByCourse(int courseId)
        {
            return _classCourses
                .Where(cc => cc.CourseId == courseId)
                .Select(cc => cc.ClassName)
                .Distinct()
                .ToList();
        }

        public void AddClassCourse(string className, int courseId)
        {
            // Check if mapping already exists
            if (!_classCourses.Any(cc => cc.ClassName == className && cc.CourseId == courseId))
            {
                _classCourses.Add(new ClassCourse
                {
                    Id = _nextId++,
                    ClassName = className,
                    CourseId = courseId
                });
            }
        }

        public void RemoveClassCourse(string className, int courseId)
        {
            _classCourses.RemoveAll(cc => cc.ClassName == className && cc.CourseId == courseId);
        }

        public bool IsCoursInClass(int courseId, string className)
        {
            return _classCourses.Any(cc => cc.CourseId == courseId && cc.ClassName == className);
        }

        // Students
        public List<Student> GetStudents() => _students.ToList();
        public Student? GetStudent(int id) => _students.FirstOrDefault(s => s.Id == id);
        public Student? GetStudentByAccessCode(string accessCode) =>
            _students.FirstOrDefault(s => s.AccessCode.Equals(accessCode, StringComparison.OrdinalIgnoreCase));

        public Student AddStudent(Student student)
        {
            student.Id = _nextId++;
            student.AccessCode = GenerateAccessCode("STUDENT");
            _students.Add(student);
            return student;
        }

        public void UpdateStudent(Student student)
        {
            var existing = _students.FirstOrDefault(s => s.Id == student.Id);
            if (existing != null)
            {
                existing.FirstName = student.FirstName;
                existing.LastName = student.LastName;
                existing.Email = student.Email;
                existing.Matricule = student.Matricule;
                existing.AssignedClass = student.AssignedClass;
            }
        }

        public void DeleteStudent(int id) => _students.RemoveAll(s => s.Id == id);

        // Teachers
        public List<Teacher> GetTeachers() => _teachers.ToList();

        public Teacher? GetTeacher(int id) => _teachers.FirstOrDefault(t => t.Id == id);

        public Teacher? GetTeacherByAccessCode(string accessCode) =>
            _teachers.FirstOrDefault(t => t.AccessCode.Equals(accessCode, StringComparison.OrdinalIgnoreCase));

        public Teacher AddTeacher(Teacher teacher)
        {
            teacher.Id = _nextId++;
            teacher.AccessCode = GenerateAccessCode("TEACHER");
            _teachers.Add(teacher);
            return teacher;
        }

        public void UpdateTeacher(Teacher teacher)
        {
            var existing = _teachers.FirstOrDefault(t => t.Id == teacher.Id);
            if (existing != null)
            {
                existing.FirstName = teacher.FirstName;
                existing.LastName = teacher.LastName;
                existing.Email = teacher.Email;
                existing.AssignedSubject = teacher.AssignedSubject;
                existing.AssignedClasses = teacher.AssignedClasses;
            }
        }

        public void DeleteTeacher(int id) => _teachers.RemoveAll(t => t.Id == id);

        // Schedules
        public List<Schedule> GetSchedules()
        {
            foreach (var schedule in _schedules)
            {
                schedule.Course = GetCourse(schedule.CourseId);
            }
            return _schedules.ToList();
        }

        public List<Schedule> GetSchedulesByClass(string className)
        {
            var schedules = _schedules.Where(s => s.ClassName == className).ToList();
            foreach (var schedule in schedules)
            {
                schedule.Course = GetCourse(schedule.CourseId);
            }
            return schedules;
        }

        public List<Schedule> GetSchedulesByCourse(int courseId)
        {
            var schedules = _schedules.Where(s => s.CourseId == courseId).ToList();
            foreach (var schedule in schedules)
            {
                schedule.Course = GetCourse(schedule.CourseId);
            }
            return schedules;
        }

        public Schedule AddSchedule(Schedule schedule)
        {
            schedule.Id = _nextId++;
            schedule.Course = GetCourse(schedule.CourseId);
            _schedules.Add(schedule);
            return schedule;
        }

        public void DeleteSchedule(int id) => _schedules.RemoveAll(s => s.Id == id);

        // Grades
        public List<Grade> GetGrades(int studentId, int courseId)
        {
            return _grades.Where(g => g.StudentId == studentId && g.CourseId == courseId).ToList();
        }

        public void SaveGrades(int studentId, int courseId, double? examGrade, double? tpGrade)
        {
            // Remove existing grades for this student/course
            _grades.RemoveAll(g => g.StudentId == studentId && g.CourseId == courseId);

            // Add new grades
            if (examGrade.HasValue)
            {
                _grades.Add(new Grade
                {
                    Id = _nextId++,
                    StudentId = studentId,
                    CourseId = courseId,
                    Type = "EXAM",
                    Value = examGrade.Value,
                    Coefficient = 2
                });
            }

            if (tpGrade.HasValue)
            {
                _grades.Add(new Grade
                {
                    Id = _nextId++,
                    StudentId = studentId,
                    CourseId = courseId,
                    Type = "TP",
                    Value = tpGrade.Value,
                    Coefficient = 1
                });
            }
        }

        public Dictionary<int, List<Grade>> GetAllGradesForStudent(int studentId)
        {
            return _grades
                .Where(g => g.StudentId == studentId)
                .GroupBy(g => g.CourseId)
                .ToDictionary(g => g.Key, g => g.ToList());
        }

        // Absences
        public List<Absence> GetAbsences() => _absences.ToList();

        public List<Absence> GetAbsencesByStudent(int studentId) =>
            _absences.Where(a => a.StudentId == studentId).ToList();

        public void ToggleAbsence(int studentId, string date, int courseId, string courseName)
        {
            var existing = _absences.FirstOrDefault(a =>
                a.StudentId == studentId && a.Date == date && a.CourseId == courseId);

            if (existing != null)
            {
                _absences.Remove(existing);
            }
            else
            {
                _absences.Add(new Absence
                {
                    Id = _nextId++,
                    StudentId = studentId,
                    Date = date,
                    CourseId = courseId,
                    CourseName = courseName
                });
            }
        }

        // Utilities
        public string GenerateAccessCode(string type)
        {
            var prefix = type == "STUDENT" ? "S" : "T";
            var random = _random.Next(1000, 9999);
            return $"{prefix}-{random}";
        }
    }
}
