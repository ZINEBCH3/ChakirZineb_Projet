using System.Globalization;
using Microsoft.EntityFrameworkCore;
using studentapp.Data;
using studentapp.Models;
using E = studentapp.Models.Entities;

namespace studentapp.Services
{
    public class SqlDataService : ISchoolDataService
    {
        private readonly ApplicationDbContext _db;
        public SqlDataService(ApplicationDbContext db) => _db = db;

        // Classes
        public List<string> GetClasses() => _db.Classes.Select(c => c.Nom).ToList();

        private E.Classe GetOrCreateClasse(string name)
        {
            var classe = _db.Classes.FirstOrDefault(c => c.Nom == name);
            if (classe == null)
            {
                classe = new E.Classe { Nom = name };
                _db.Classes.Add(classe);
                _db.SaveChanges();
            }
            return classe;
        }

        // Courses
        private static Course ToCourse(E.Matiere m) => new()
        {
            Id = m.Id,
            Code = m.Code,
            Title = m.Titre,
            Credits = m.Credits,
            Coefficient = m.Coefficient
        };

        public List<Course> GetCourses() => _db.Matieres.ToList().Select(ToCourse).ToList();

        public Course? GetCourse(int id)
        {
            var m = _db.Matieres.Find(id);
            return m == null ? null : ToCourse(m);
        }

        public List<ClassCourse> GetClassCourses() =>
            _db.ClasseMatieres.Include(x => x.Classe).Include(x => x.Matiere).ToList()
                .Select(x => new ClassCourse
                {
                    Id = x.Id,
                    ClassName = x.Classe!.Nom,
                    CourseId = x.MatiereId,
                    Course = ToCourse(x.Matiere!)
                }).ToList();

        public List<Course> GetCoursesByClass(string className) =>
            GetClassCourses().Where(x => x.ClassName == className).Select(x => x.Course!).ToList();

        public List<string> GetClassesByCourse(int courseId) =>
            GetClassCourses().Where(x => x.CourseId == courseId).Select(x => x.ClassName).Distinct().ToList();

        public bool IsCoursInClass(int courseId, string className) =>
            _db.ClasseMatieres.Any(x => x.MatiereId == courseId && x.Classe!.Nom == className);

        public void AddClassCourse(string className, int courseId)
        {
            if (IsCoursInClass(courseId, className)) return;
            _db.ClasseMatieres.Add(new E.ClasseMatiere
            {
                ClasseId = GetOrCreateClasse(className).Id,
                MatiereId = courseId
            });
            _db.SaveChanges();
        }

        public void RemoveClassCourse(string className, int courseId)
        {
            _db.ClasseMatieres.RemoveRange(
                _db.ClasseMatieres.Where(x => x.MatiereId == courseId && x.Classe!.Nom == className));
            _db.SaveChanges();
        }

        // Students
        private static Student ToStudent(E.Etudiant e) => new()
        {
            Id = e.Id,
            FirstName = e.Prenom,
            LastName = e.Nom,
            Email = e.Email,
            Matricule = e.Matricule,
            AccessCode = e.AccessCode,
            AssignedClass = e.Classe?.Nom ?? ""
        };

        public List<Student> GetStudents() =>
            _db.Etudiants.Include(e => e.Classe).ToList().Select(ToStudent).ToList();

        public Student? GetStudent(int id) => GetStudents().FirstOrDefault(s => s.Id == id);

        public Student? GetStudentByAccessCode(string accessCode) =>
            GetStudents().FirstOrDefault(s => s.AccessCode.Equals(accessCode, StringComparison.OrdinalIgnoreCase));

        private void CopyStudent(Student s, E.Etudiant e)
        {
            e.Prenom = s.FirstName;
            e.Nom = s.LastName;
            e.Email = s.Email ?? "";
            e.Matricule = s.Matricule ?? "";
            e.ClasseId = GetOrCreateClasse(s.AssignedClass).Id;
        }

        public Student AddStudent(Student student)
        {
            var e = new E.Etudiant { AccessCode = GenerateAccessCode("STUDENT") };
            CopyStudent(student, e);
            _db.Etudiants.Add(e);
            _db.SaveChanges();
            student.Id = e.Id;
            student.AccessCode = e.AccessCode;
            return student;
        }

        public void UpdateStudent(Student student)
        {
            var e = _db.Etudiants.Find(student.Id);
            if (e == null) return;
            CopyStudent(student, e);
            _db.SaveChanges();
        }

        public void DeleteStudent(int id)
        {
            var e = _db.Etudiants.Find(id);
            if (e == null) return;
            _db.Etudiants.Remove(e);
            _db.SaveChanges();
        }

        // Teachers
        private static Teacher ToTeacher(E.Enseignant e) => new()
        {
            Id = e.Id,
            FirstName = e.Prenom,
            LastName = e.Nom,
            Email = e.Email,
            AccessCode = e.AccessCode,
            AssignedSubject = e.AssignedSubject,
            AssignedClasses = string.Join(", ", e.Classes.Select(c => c.Nom))
        };

        public List<Teacher> GetTeachers() =>
            _db.Enseignants.Include(e => e.Classes).ToList().Select(ToTeacher).ToList();

        public Teacher? GetTeacher(int id) => GetTeachers().FirstOrDefault(t => t.Id == id);

        public Teacher? GetTeacherByAccessCode(string accessCode) =>
            GetTeachers().FirstOrDefault(t => t.AccessCode.Equals(accessCode, StringComparison.OrdinalIgnoreCase));

        private void CopyTeacher(Teacher t, E.Enseignant e)
        {
            e.Prenom = t.FirstName;
            e.Nom = t.LastName;
            e.Email = t.Email ?? "";
            e.AssignedSubject = t.AssignedSubject ?? "";
            e.Classes.Clear();
            foreach (var name in t.GetAssignedClassesList().Distinct())
                e.Classes.Add(GetOrCreateClasse(name));
        }

        public Teacher AddTeacher(Teacher teacher)
        {
            var e = new E.Enseignant { AccessCode = GenerateAccessCode("TEACHER") };
            CopyTeacher(teacher, e);
            _db.Enseignants.Add(e);
            _db.SaveChanges();
            teacher.Id = e.Id;
            teacher.AccessCode = e.AccessCode;
            return teacher;
        }

        public void UpdateTeacher(Teacher teacher)
        {
            var e = _db.Enseignants.Include(x => x.Classes).FirstOrDefault(x => x.Id == teacher.Id);
            if (e == null) return;
            CopyTeacher(teacher, e);
            _db.SaveChanges();
        }

        public void DeleteTeacher(int id)
        {
            var e = _db.Enseignants.Find(id);
            if (e == null) return;
            _db.Enseignants.Remove(e);
            _db.SaveChanges();
        }

        // Schedules
        public List<Schedule> GetSchedules() =>
            _db.Seances.Include(s => s.Classe).Include(s => s.Matiere).ToList()
                .Select(s => new Schedule
                {
                    Id = s.Id,
                    CourseId = s.MatiereId,
                    Course = ToCourse(s.Matiere!),
                    Day = s.Jour.ToString(),
                    Room = s.Salle,
                    ClassName = s.Classe!.Nom,
                    StartTime = s.HeureDebut.ToString(@"hh\:mm"),
                    EndTime = s.HeureFin.ToString(@"hh\:mm")
                }).ToList();

        public List<Schedule> GetSchedulesByClass(string className) =>
            GetSchedules().Where(s => s.ClassName == className).ToList();

        public List<Schedule> GetSchedulesByCourse(int courseId) =>
            GetSchedules().Where(s => s.CourseId == courseId).ToList();

        public Schedule AddSchedule(Schedule schedule)
        {
            var s = new E.Seance
            {
                Jour = Enum.Parse<DayOfWeek>(schedule.Day),
                HeureDebut = TimeSpan.Parse(schedule.StartTime),
                HeureFin = TimeSpan.Parse(schedule.EndTime),
                Salle = schedule.Room ?? "",
                ClasseId = GetOrCreateClasse(schedule.ClassName).Id,
                MatiereId = schedule.CourseId
            };
            _db.Seances.Add(s);
            _db.SaveChanges();
            schedule.Id = s.Id;
            return schedule;
        }

        public void DeleteSchedule(int id)
        {
            var s = _db.Seances.Find(id);
            if (s == null) return;
            _db.Seances.Remove(s);
            _db.SaveChanges();
        }

        // Grades
        private static Grade ToGrade(E.Note n) => new()
        {
            Id = n.Id,
            StudentId = n.EtudiantId,
            CourseId = n.MatiereId,
            Type = n.Type,
            Value = n.Valeur,
            Coefficient = n.Coefficient
        };

        public List<Grade> GetGrades(int studentId, int courseId) =>
            _db.Notes.Where(n => n.EtudiantId == studentId && n.MatiereId == courseId)
                .ToList().Select(ToGrade).ToList();

        public void SaveGrades(int studentId, int courseId, double? examGrade, double? tpGrade)
        {
            _db.Notes.RemoveRange(_db.Notes.Where(n => n.EtudiantId == studentId && n.MatiereId == courseId));
            void Add(string type, double? value, int coefficient)
            {
                if (value.HasValue)
                    _db.Notes.Add(new E.Note
                    {
                        EtudiantId = studentId,
                        MatiereId = courseId,
                        Type = type,
                        Valeur = value.Value,
                        Coefficient = coefficient
                    });
            }
            Add("EXAM", examGrade, 2);
            Add("TP", tpGrade, 1);
            _db.SaveChanges();
        }

        public Dictionary<int, List<Grade>> GetAllGradesForStudent(int studentId) =>
            _db.Notes.Where(n => n.EtudiantId == studentId).ToList().Select(ToGrade)
                .GroupBy(g => g.CourseId).ToDictionary(g => g.Key, g => g.ToList());

        // Absences
        public List<Absence> GetAbsences() =>
            _db.Absences.Include(a => a.Matiere).ToList().Select(a => new Absence
            {
                Id = a.Id,
                StudentId = a.EtudiantId,
                CourseId = a.MatiereId,
                Date = a.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                CourseName = $"{a.Matiere!.Code} - {a.Matiere.Titre}"
            }).ToList();

        public List<Absence> GetAbsencesByStudent(int studentId) =>
            GetAbsences().Where(a => a.StudentId == studentId).ToList();

        public void ToggleAbsence(int studentId, string date, int courseId, string courseName)
        {
            var day = DateTime.Parse(date, CultureInfo.InvariantCulture);
            var existing = _db.Absences.FirstOrDefault(a =>
                a.EtudiantId == studentId && a.MatiereId == courseId && a.Date == day);

            if (existing != null) _db.Absences.Remove(existing);
            else _db.Absences.Add(new E.Absence { EtudiantId = studentId, MatiereId = courseId, Date = day });
            _db.SaveChanges();
        }

        public string GenerateAccessCode(string type) =>
            $"{(type == "STUDENT" ? "S" : "T")}-{Random.Shared.Next(1000, 9999)}";

        // Test data, inserted only when the database has no course yet
        public void Seed()
        {
            if (_db.Matieres.Any()) return;

            var math = new E.Matiere { Code = "MAT101", Titre = "Mathematics", Credits = 3, Coefficient = 2 };
            var db = new E.Matiere { Code = "DB301", Titre = "Database Systems", Credits = 3, Coefficient = 3 };
            _db.Matieres.AddRange(math, db);
            _db.SaveChanges();

            AddClassCourse("DEV101", math.Id);
            AddClassCourse("DEV101", db.Id);

            var classe = GetOrCreateClasse("DEV101");
            _db.Etudiants.Add(new E.Etudiant
            {
                Prenom = "Aisha",
                Nom = "taguenza",
                Email = "Tagenuza@school.com",
                Matricule = "2026-001",
                AccessCode = "S-1001",
                ClasseId = classe.Id
            });
            _db.Enseignants.Add(new E.Enseignant
            {
                Prenom = "Prof",
                Nom = "Database",
                Email = "db@school.com",
                AccessCode = "T-2001",
                AssignedSubject = "DB301 - Database Systems",
                Classes = new() { classe }
            });
            _db.SaveChanges();
        }
    }
}