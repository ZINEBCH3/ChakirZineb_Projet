using Google.Cloud.Firestore;
using studentapp.Models;

namespace studentapp.Services
{
    public interface IFirebaseService
    {
        // Students
        Task<List<Student>> GetStudentsAsync();
        Task<Student?> GetStudentAsync(string id);
        Task<Student?> GetStudentByAccessCodeAsync(string accessCode);
        Task<string> AddStudentAsync(Student student);
        Task UpdateStudentAsync(string id, Student student);
        Task DeleteStudentAsync(string id);

        // Teachers
        Task<List<Teacher>> GetTeachersAsync();
        Task<Teacher?> GetTeacherAsync(string id);
        Task<Teacher?> GetTeacherByAccessCodeAsync(string accessCode);
        Task<string> AddTeacherAsync(Teacher teacher);
        Task UpdateTeacherAsync(string id, Teacher teacher);
        Task DeleteTeacherAsync(string id);

        // Courses
        Task<List<Course>> GetCoursesAsync();
        Task<Course?> GetCourseAsync(string id);
        Task<string> AddCourseAsync(Course course);
        Task UpdateCourseAsync(string id, Course course);
        Task DeleteCourseAsync(string id);
        
        // Class-Course Mappings
        Task<List<ClassCourse>> GetClassCoursesAsync();
        Task<List<Course>> GetCoursesByClassAsync(string className);
        Task<List<string>> GetClassesByCourseAsync(int courseId);
        Task<string> AddClassCourseAsync(string className, int courseId);
        Task DeleteClassCourseAsync(string id);

        // Grades
        Task<List<Grade>> GetGradesByStudentAsync(int studentId);
        Task<List<Grade>> GetGradesByCourseAsync(int courseId);
        Task<string> AddGradeAsync(Grade grade);
        Task UpdateGradeAsync(string id, Grade grade);
        Task DeleteGradeAsync(string id);

        // Schedules
        Task<List<Schedule>> GetSchedulesAsync();
        Task<List<Schedule>> GetSchedulesByClassAsync(string className);
        Task<string> AddScheduleAsync(Schedule schedule);
        Task DeleteScheduleAsync(string id);

        // Absences
        Task<List<Absence>> GetAbsencesByStudentAsync(int studentId);
        Task<string> AddAbsenceAsync(Absence absence);
        Task DeleteAbsenceAsync(string id);
    }

    public class FirebaseService : IFirebaseService
    {
        // Null when firebase-credentials.json is missing: the app then runs on the in-memory sample data
        private readonly FirestoreDb? _db;
        private static readonly Random _random = new();
        
        // Cache for courses to convert old AssignedSubjectId to AssignedSubject string
        private List<Course>? _coursesCache;
        private List<ClassCourse>? _classCoursesCache;

        public FirebaseService(IConfiguration configuration, ILogger<FirebaseService> logger)
        {
            var credentialsPath = configuration["Firebase:CredentialsPath"];
            var projectId = configuration["Firebase:ProjectId"];

            var fullPath = Path.Combine(Directory.GetCurrentDirectory(), credentialsPath ?? "firebase-credentials.json");

            if (!File.Exists(fullPath))
            {
                logger.LogWarning("Firebase key not found at {Path}. Running on in-memory sample data only.", fullPath);
                return;
            }

            Environment.SetEnvironmentVariable("GOOGLE_APPLICATION_CREDENTIALS", fullPath);

            _db = FirestoreDb.Create(projectId);
        }

        // Throws when Firebase is not configured, so callers fall back to the in-memory data
        private FirestoreDb Db => _db ?? throw new InvalidOperationException("Firebase is not configured (firebase-credentials.json is missing).");

        #region Students

        public async Task<List<Student>> GetStudentsAsync()
        {
            // Empty (not an error) so admin edit/delete fall back to the in-memory list
            if (_db == null) return new List<Student>();

            var snapshot = await Db.Collection("students").GetSnapshotAsync();
            return snapshot.Documents.Select(doc => DocumentToStudent(doc)).ToList();
        }

        public async Task<Student?> GetStudentAsync(string id)
        {
            var doc = await Db.Collection("students").Document(id).GetSnapshotAsync();
            return doc.Exists ? DocumentToStudent(doc) : null;
        }

        public async Task<Student?> GetStudentByAccessCodeAsync(string accessCode)
        {
            var snapshot = await Db.Collection("students").GetSnapshotAsync();
            var doc = snapshot.Documents.FirstOrDefault(d => 
                string.Equals(d.GetValue<string>("AccessCode"), accessCode, StringComparison.OrdinalIgnoreCase));
            return doc != null ? DocumentToStudent(doc) : null;
        }

        public async Task<string> AddStudentAsync(Student student)
        {
            if (_db != null) student.AccessCode = GenerateAccessCode("STUDENT");
            var docRef = await Db.Collection("students").AddAsync(StudentToDocument(student));
            student.FirebaseDocId = docRef.Id;
            return docRef.Id;
        }

        public async Task UpdateStudentAsync(string id, Student student)
        {
            if (!string.IsNullOrEmpty(student.AccessCode))
            {
                student.AccessCode = student.AccessCode.ToUpperInvariant();
            }
            await Db.Collection("students").Document(id).SetAsync(StudentToDocument(student), SetOptions.MergeAll);
        }

        public async Task DeleteStudentAsync(string id)
        {
            await Db.Collection("students").Document(id).DeleteAsync();
        }

        private Student DocumentToStudent(DocumentSnapshot doc)
        {
            return new Student
            {
                Id = int.TryParse(doc.Id, out var id) ? id : doc.Id.GetHashCode(),
                FirebaseDocId = doc.Id,
                FirstName = doc.GetValue<string>("FirstName") ?? "",
                LastName = doc.GetValue<string>("LastName") ?? "",
                Email = doc.GetValue<string>("Email") ?? "",
                Matricule = doc.GetValue<string>("Matricule") ?? "",
                AssignedClass = doc.GetValue<string>("AssignedClass") ?? "",
                AccessCode = doc.GetValue<string>("AccessCode") ?? ""
            };
        }

        private Dictionary<string, object> StudentToDocument(Student student)
        {
            return new Dictionary<string, object>
            {
                { "FirstName", student.FirstName },
                { "LastName", student.LastName },
                { "Email", student.Email ?? "" },
                { "Matricule", student.Matricule ?? "" },
                { "AssignedClass", student.AssignedClass ?? "" },
                { "AccessCode", student.AccessCode?.ToUpperInvariant() ?? "" }
            };
        }

        #endregion

        #region Teachers

        public async Task<List<Teacher>> GetTeachersAsync()
        {
            // Empty (not an error) so admin edit/delete fall back to the in-memory list
            if (_db == null) return new List<Teacher>();

            var snapshot = await Db.Collection("teachers").GetSnapshotAsync();
            var teachers = new List<Teacher>();
            
            var courses = await GetCoursesAsync();
            
            foreach (var doc in snapshot.Documents)
            {
                var teacher = DocumentToTeacher(doc, courses);
                teachers.Add(teacher);
            }
            
            return teachers;
        }

        public async Task<Teacher?> GetTeacherAsync(string id)
        {
            var doc = await Db.Collection("teachers").Document(id).GetSnapshotAsync();
            if (!doc.Exists) return null;
            
            var courses = await GetCoursesAsync();
            return DocumentToTeacher(doc, courses);
        }

        public async Task<Teacher?> GetTeacherByAccessCodeAsync(string accessCode)
        {
            var snapshot = await Db.Collection("teachers").GetSnapshotAsync();
            var doc = snapshot.Documents.FirstOrDefault(d => 
                string.Equals(d.GetValue<string>("AccessCode"), accessCode, StringComparison.OrdinalIgnoreCase));
            
            if (doc == null) return null;
            
            var courses = await GetCoursesAsync();
            return DocumentToTeacher(doc, courses);
        }

        public async Task<string> AddTeacherAsync(Teacher teacher)
        {
            if (_db != null) teacher.AccessCode = GenerateAccessCode("TEACHER");
            var docRef = await Db.Collection("teachers").AddAsync(TeacherToDocument(teacher));
            teacher.FirebaseDocId = docRef.Id;
            return docRef.Id;
        }

        public async Task UpdateTeacherAsync(string id, Teacher teacher)
        {
            if (!string.IsNullOrEmpty(teacher.AccessCode))
            {
                teacher.AccessCode = teacher.AccessCode.ToUpperInvariant();
            }
            await Db.Collection("teachers").Document(id).SetAsync(TeacherToDocument(teacher), SetOptions.MergeAll);
        }

        public async Task DeleteTeacherAsync(string id)
        {
            await Db.Collection("teachers").Document(id).DeleteAsync();
        }

        private Teacher DocumentToTeacher(DocumentSnapshot doc, List<Course> courses)
        {
            var teacher = new Teacher
            {
                Id = int.TryParse(doc.Id, out var id) ? id : doc.Id.GetHashCode(),
                FirebaseDocId = doc.Id,
                FirstName = doc.GetValue<string>("FirstName") ?? "",
                LastName = doc.GetValue<string>("LastName") ?? "",
                Email = doc.GetValue<string>("Email") ?? "",
                AccessCode = doc.GetValue<string>("AccessCode") ?? "",
                AssignedClasses = doc.ContainsField("AssignedClasses") ? doc.GetValue<string>("AssignedClasses") ?? "" : ""
            };
            
            // Backwards compatibility: if AssignedClasses is empty, try old AssignedClass field
            if (string.IsNullOrEmpty(teacher.AssignedClasses) && doc.ContainsField("AssignedClass"))
            {
                teacher.AssignedClasses = doc.GetValue<string>("AssignedClass") ?? "";
            }
            
            // First try to read the new AssignedSubject field (string)
            if (doc.ContainsField("AssignedSubject"))
            {
                teacher.AssignedSubject = doc.GetValue<string>("AssignedSubject") ?? "";
            }
            
            // If AssignedSubject is empty, try backwards compatibility with old AssignedSubjectId
            if (string.IsNullOrEmpty(teacher.AssignedSubject) && doc.ContainsField("AssignedSubjectId"))
            {
                var subjectIdStr = doc.GetValue<string>("AssignedSubjectId");
                if (!string.IsNullOrEmpty(subjectIdStr) && int.TryParse(subjectIdStr, out var subjectId))
                {
                    // Find the course and convert to string format
                    var course = courses.FirstOrDefault(c => c.Id == subjectId);
                    if (course != null)
                    {
                        teacher.AssignedSubject = $"{course.Code} - {course.Title}";
                    }
                }
            }
            
            return teacher;
        }

        private Dictionary<string, object> TeacherToDocument(Teacher teacher)
        {
            return new Dictionary<string, object>
            {
                { "FirstName", teacher.FirstName },
                { "LastName", teacher.LastName },
                { "Email", teacher.Email ?? "" },
                { "AssignedSubject", teacher.AssignedSubject ?? "" },
                { "AssignedClasses", teacher.AssignedClasses ?? "" },
                { "AccessCode", teacher.AccessCode?.ToUpperInvariant() ?? "" }
            };
        }

        #endregion

        #region Courses

        public async Task<List<Course>> GetCoursesAsync()
        {
            if (_coursesCache != null)
            {
                return _coursesCache;
            }
            
            var snapshot = await Db.Collection("courses").GetSnapshotAsync();
            _coursesCache = snapshot.Documents.Select(doc => DocumentToCourse(doc)).ToList();
            return _coursesCache;
        }

        public async Task<Course?> GetCourseAsync(string id)
        {
            var doc = await Db.Collection("courses").Document(id).GetSnapshotAsync();
            return doc.Exists ? DocumentToCourse(doc) : null;
        }

        public async Task<string> AddCourseAsync(Course course)
        {
            _coursesCache = null;
            var docRef = await Db.Collection("courses").AddAsync(CourseToDocument(course));
            return docRef.Id;
        }

        public async Task UpdateCourseAsync(string id, Course course)
        {
            _coursesCache = null;
            await Db.Collection("courses").Document(id).SetAsync(CourseToDocument(course), SetOptions.MergeAll);
        }

        public async Task DeleteCourseAsync(string id)
        {
            _coursesCache = null;
            await Db.Collection("courses").Document(id).DeleteAsync();
        }

        private Course DocumentToCourse(DocumentSnapshot doc)
        {
            int courseId;
            if (doc.ContainsField("Id") && int.TryParse(doc.GetValue<string>("Id"), out var fieldId))
            {
                courseId = fieldId;
            }
            else if (int.TryParse(doc.Id, out var docId))
            {
                courseId = docId;
            }
            else
            {
                courseId = doc.Id.GetHashCode();
            }
            
            return new Course
            {
                Id = courseId,
                Code = doc.GetValue<string>("Code") ?? "",
                Title = doc.GetValue<string>("Title") ?? "",
                Credits = doc.ContainsField("Credits") ? doc.GetValue<int>("Credits") : 3
            };
        }

        private Dictionary<string, object> CourseToDocument(Course course)
        {
            return new Dictionary<string, object>
            {
                { "Id", course.Id.ToString() },
                { "Code", course.Code },
                { "Title", course.Title },
                { "Credits", course.Credits }
            };
        }

        #endregion

        #region Class-Course Mappings

        public async Task<List<ClassCourse>> GetClassCoursesAsync()
        {
            if (_classCoursesCache != null)
            {
                return _classCoursesCache;
            }
            
            var snapshot = await Db.Collection("classCourses").GetSnapshotAsync();
            var courses = await GetCoursesAsync();
            
            _classCoursesCache = snapshot.Documents.Select(doc => {
                var cc = DocumentToClassCourse(doc);
                cc.Course = courses.FirstOrDefault(c => c.Id == cc.CourseId);
                return cc;
            }).ToList();
            
            return _classCoursesCache;
        }

        public async Task<List<Course>> GetCoursesByClassAsync(string className)
        {
            var classCourses = await GetClassCoursesAsync();
            var courseIds = classCourses
                .Where(cc => cc.ClassName == className)
                .Select(cc => cc.CourseId)
                .ToList();
            
            var courses = await GetCoursesAsync();
            return courses.Where(c => courseIds.Contains(c.Id)).ToList();
        }

        public async Task<List<string>> GetClassesByCourseAsync(int courseId)
        {
            var classCourses = await GetClassCoursesAsync();
            return classCourses
                .Where(cc => cc.CourseId == courseId)
                .Select(cc => cc.ClassName)
                .Distinct()
                .ToList();
        }

        public async Task<string> AddClassCourseAsync(string className, int courseId)
        {
            _classCoursesCache = null;
            var classCourse = new Dictionary<string, object>
            {
                { "ClassName", className },
                { "CourseId", courseId.ToString() }
            };
            var docRef = await Db.Collection("classCourses").AddAsync(classCourse);
            return docRef.Id;
        }

        public async Task DeleteClassCourseAsync(string id)
        {
            _classCoursesCache = null;
            await Db.Collection("classCourses").Document(id).DeleteAsync();
        }

        private ClassCourse DocumentToClassCourse(DocumentSnapshot doc)
        {
            return new ClassCourse
            {
                Id = int.TryParse(doc.Id, out var id) ? id : doc.Id.GetHashCode(),
                ClassName = doc.GetValue<string>("ClassName") ?? "",
                CourseId = doc.ContainsField("CourseId") ? int.TryParse(doc.GetValue<string>("CourseId"), out var cId) ? cId : 0 : 0
            };
        }

        #endregion

        #region Grades

        public async Task<List<Grade>> GetGradesByStudentAsync(int studentId)
        {
            var query = Db.Collection("grades").WhereEqualTo("StudentId", studentId.ToString());
            var snapshot = await query.GetSnapshotAsync();
            return snapshot.Documents.Select(doc => DocumentToGrade(doc)).ToList();
        }

        public async Task<List<Grade>> GetGradesByCourseAsync(int courseId)
        {
            var query = Db.Collection("grades").WhereEqualTo("CourseId", courseId.ToString());
            var snapshot = await query.GetSnapshotAsync();
            return snapshot.Documents.Select(doc => DocumentToGrade(doc)).ToList();
        }

        public async Task<string> AddGradeAsync(Grade grade)
        {
            var docRef = await Db.Collection("grades").AddAsync(GradeToDocument(grade));
            return docRef.Id;
        }

        public async Task UpdateGradeAsync(string id, Grade grade)
        {
            await Db.Collection("grades").Document(id).SetAsync(GradeToDocument(grade), SetOptions.MergeAll);
        }

        public async Task DeleteGradeAsync(string id)
        {
            await Db.Collection("grades").Document(id).DeleteAsync();
        }

        private Grade DocumentToGrade(DocumentSnapshot doc)
        {
            return new Grade
            {
                Id = int.TryParse(doc.Id, out var id) ? id : doc.Id.GetHashCode(),
                StudentId = doc.ContainsField("StudentId") ? int.TryParse(doc.GetValue<string>("StudentId"), out var sId) ? sId : 0 : 0,
                CourseId = doc.ContainsField("CourseId") ? int.TryParse(doc.GetValue<string>("CourseId"), out var cId) ? cId : 0 : 0,
                Type = doc.GetValue<string>("Type") ?? "",
                Value = doc.ContainsField("Value") ? doc.GetValue<double>("Value") : 0,
                Coefficient = doc.ContainsField("Coefficient") ? doc.GetValue<int>("Coefficient") : 1
            };
        }

        private Dictionary<string, object> GradeToDocument(Grade grade)
        {
            return new Dictionary<string, object>
            {
                { "StudentId", grade.StudentId.ToString() },
                { "CourseId", grade.CourseId.ToString() },
                { "Type", grade.Type },
                { "Value", grade.Value },
                { "Coefficient", grade.Coefficient }
            };
        }

        #endregion

        #region Schedules

        public async Task<List<Schedule>> GetSchedulesAsync()
        {
            var snapshot = await Db.Collection("schedules").GetSnapshotAsync();
            return snapshot.Documents.Select(doc => DocumentToSchedule(doc)).ToList();
        }

        public async Task<List<Schedule>> GetSchedulesByClassAsync(string className)
        {
            var query = Db.Collection("schedules").WhereEqualTo("ClassName", className);
            var snapshot = await query.GetSnapshotAsync();
            return snapshot.Documents.Select(doc => DocumentToSchedule(doc)).ToList();
        }

        public async Task<string> AddScheduleAsync(Schedule schedule)
        {
            var docRef = await Db.Collection("schedules").AddAsync(ScheduleToDocument(schedule));
            schedule.FirebaseDocId = docRef.Id;
            return docRef.Id;
        }

        public async Task DeleteScheduleAsync(string id)
        {
            await Db.Collection("schedules").Document(id).DeleteAsync();
        }

        private Schedule DocumentToSchedule(DocumentSnapshot doc)
        {
            return new Schedule
            {
                Id = int.TryParse(doc.Id, out var id) ? id : doc.Id.GetHashCode(),
                FirebaseDocId = doc.Id,
                CourseId = doc.ContainsField("CourseId") ? int.TryParse(doc.GetValue<string>("CourseId"), out var cId) ? cId : 0 : 0,
                Day = doc.GetValue<string>("Day") ?? "",
                StartTime = doc.GetValue<string>("StartTime") ?? "",
                EndTime = doc.GetValue<string>("EndTime") ?? "",
                Room = doc.GetValue<string>("Room") ?? "",
                ClassName = doc.GetValue<string>("ClassName") ?? ""
            };
        }

        private Dictionary<string, object> ScheduleToDocument(Schedule schedule)
        {
            return new Dictionary<string, object>
            {
                { "CourseId", schedule.CourseId.ToString() },
                { "Day", schedule.Day },
                { "StartTime", schedule.StartTime },
                { "EndTime", schedule.EndTime },
                { "Room", schedule.Room },
                { "ClassName", schedule.ClassName }
            };
        }

        #endregion

        #region Absences

        public async Task<List<Absence>> GetAbsencesByStudentAsync(int studentId)
        {
            var query = Db.Collection("absences").WhereEqualTo("StudentId", studentId.ToString());
            var snapshot = await query.GetSnapshotAsync();
            return snapshot.Documents.Select(doc => DocumentToAbsence(doc)).ToList();
        }

        public async Task<string> AddAbsenceAsync(Absence absence)
        {
            var docRef = await Db.Collection("absences").AddAsync(AbsenceToDocument(absence));
            return docRef.Id;
        }

        public async Task DeleteAbsenceAsync(string id)
        {
            await Db.Collection("absences").Document(id).DeleteAsync();
        }

        private Absence DocumentToAbsence(DocumentSnapshot doc)
        {
            return new Absence
            {
                Id = int.TryParse(doc.Id, out var id) ? id : doc.Id.GetHashCode(),
                StudentId = doc.ContainsField("StudentId") ? int.TryParse(doc.GetValue<string>("StudentId"), out var sId) ? sId : 0 : 0,
                Date = doc.GetValue<string>("Date") ?? "",
                CourseId = doc.ContainsField("CourseId") ? int.TryParse(doc.GetValue<string>("CourseId"), out var cId) ? cId : 0 : 0,
                CourseName = doc.GetValue<string>("CourseName") ?? ""
            };
        }

        private Dictionary<string, object> AbsenceToDocument(Absence absence)
        {
            return new Dictionary<string, object>
            {
                { "StudentId", absence.StudentId.ToString() },
                { "Date", absence.Date },
                { "CourseId", absence.CourseId.ToString() },
                { "CourseName", absence.CourseName }
            };
        }

        #endregion

        #region Utilities

        private string GenerateAccessCode(string type)
        {
            var prefix = type == "STUDENT" ? "S" : "T";
            var random = _random.Next(1000, 9999);
            return $"{prefix}-{random}";
        }

        #endregion
    }
}
