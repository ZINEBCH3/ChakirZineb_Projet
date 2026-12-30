using Microsoft.AspNetCore.Mvc;
using studentapp.Models;
using studentapp.Models.ViewModels;
using studentapp.Services;
using Microsoft.AspNetCore.Authorization;

namespace studentapp.Controllers
{
    [Authorize(Roles = "Student")]
    public class StudentController : Controller
    {
        private readonly ISchoolDataService _dataService;
        private readonly IFirebaseService _firebaseService;
        private readonly ILogger<StudentController> _logger;

        public StudentController(ISchoolDataService dataService, IFirebaseService firebaseService, ILogger<StudentController> logger)
        {
            _dataService = dataService;
            _firebaseService = firebaseService;
            _logger = logger;
        }

        private bool IsStudent()
        {
            var role = HttpContext.Session.GetString("Role");
            return role == "Student";
        }

        private int GetStudentId() => HttpContext.Session.GetInt32("UserId") ?? 0;
        private string GetAssignedClass() => HttpContext.Session.GetString("AssignedClass") ?? "";

        private async Task<Student?> GetCurrentStudentAsync()
        {
            var studentId = GetStudentId();
            
            // Try in-memory service first
            var student = _dataService.GetStudent(studentId);
            if (student != null) return student;

            // Try Firebase - get all students and find by Id
            try
            {
                var firebaseStudents = await _firebaseService.GetStudentsAsync();
                student = firebaseStudents.FirstOrDefault(s => s.Id == studentId);
                if (student != null) return student;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Firebase connection failed when fetching student data");
            }

            // Create a student object from session data as last resort
            var firstName = HttpContext.Session.GetString("FirstName");
            var lastName = HttpContext.Session.GetString("LastName");
            var assignedClass = HttpContext.Session.GetString("AssignedClass");

            if (!string.IsNullOrEmpty(firstName) && !string.IsNullOrEmpty(lastName))
            {
                return new Student
                {
                    Id = studentId,
                    FirstName = firstName,
                    LastName = lastName,
                    AssignedClass = assignedClass ?? ""
                };
            }

            return null;
        }

        public async Task<IActionResult> Dashboard()
        {
            if (!IsStudent()) return RedirectToAction("Login", "Account");

            var student = await GetCurrentStudentAsync();

            if (student == null) return RedirectToAction("Login", "Account");

            var model = new StudentDashboardViewModel
            {
                Student = student,
                AssignedClass = student.AssignedClass
            };

            ViewBag.FirstName = HttpContext.Session.GetString("FirstName");
            ViewBag.LastName = HttpContext.Session.GetString("LastName");

            return View(model);
        }

        public async Task<IActionResult> Transcript()
        {
            if (!IsStudent()) return RedirectToAction("Login", "Account");

            var student = await GetCurrentStudentAsync();

            if (student == null) return RedirectToAction("Login", "Account");

            var studentId = student.Id;
            var assignedClass = student.AssignedClass;
            
            // Only get courses that are assigned to the student's class
            var courses = _dataService.GetCoursesByClass(assignedClass);
            
            // Try to get grades from Firebase first, then fallback to in-memory
            Dictionary<int, List<Grade>> allGrades;
            try
            {
                var firebaseGrades = await _firebaseService.GetGradesByStudentAsync(studentId);
                allGrades = firebaseGrades
                    .GroupBy(g => g.CourseId)
                    .ToDictionary(g => g.Key, g => g.ToList());
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Firebase connection failed when fetching grades, using in-memory service");
                allGrades = _dataService.GetAllGradesForStudent(studentId);
            }

            var courseGrades = new List<CourseGradeInfo>();
            double totalWeightedPoints = 0;
            int totalCoefficients = 0;

            foreach (var course in courses)
            {
                var grades = allGrades.ContainsKey(course.Id) ? allGrades[course.Id] : new List<Grade>();
                var average = CalculateAverage(grades);

                courseGrades.Add(new CourseGradeInfo
                {
                    Course = course,
                    Grades = grades,
                    Average = average
                });

                if (grades.Any())
                {
                    // Use course coefficient for weighted GPA calculation
                    totalWeightedPoints += average * course.Coefficient;
                    totalCoefficients += course.Coefficient;
                }
            }

            // Calculate weighted GPA based on course coefficients
            var gpa = totalCoefficients > 0 ? Math.Round(totalWeightedPoints / totalCoefficients, 2) : 0;

            var model = new TranscriptViewModel
            {
                Student = student,
                CourseGrades = courseGrades,
                GPA = gpa
            };

            ViewBag.FirstName = HttpContext.Session.GetString("FirstName");
            ViewBag.LastName = HttpContext.Session.GetString("LastName");
            ViewBag.AssignedClass = assignedClass;

            return View(model);
        }

        public async Task<IActionResult> Attendance()
        {
            if (!IsStudent()) return RedirectToAction("Login", "Account");

            var student = await GetCurrentStudentAsync();

            if (student == null) return RedirectToAction("Login", "Account");

            var studentId = student.Id;
            
            // Try to get absences from Firebase first, then fallback to in-memory
            List<Absence> absences;
            try
            {
                absences = await _firebaseService.GetAbsencesByStudentAsync(studentId);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Firebase connection failed when fetching absences, using in-memory service");
                absences = _dataService.GetAbsencesByStudent(studentId);
            }

            var model = new StudentAttendanceViewModel
            {
                Student = student,
                Absences = absences,
                TotalAbsences = absences.Count
            };

            ViewBag.FirstName = HttpContext.Session.GetString("FirstName");
            ViewBag.LastName = HttpContext.Session.GetString("LastName");

            return View(model);
        }

        public async Task<IActionResult> Schedule()
        {
            if (!IsStudent()) return RedirectToAction("Login", "Account");

            var assignedClass = GetAssignedClass();
            
            // Try to get schedules from Firebase first, then fallback to in-memory
            List<Schedule> schedules;
            try
            {
                schedules = await _firebaseService.GetSchedulesByClassAsync(assignedClass);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Firebase connection failed when fetching schedules, using in-memory service");
                schedules = _dataService.GetSchedulesByClass(assignedClass);
            }

            var model = new StudentScheduleViewModel
            {
                AssignedClass = assignedClass,
                Schedules = schedules
            };

            ViewBag.FirstName = HttpContext.Session.GetString("FirstName");
            ViewBag.LastName = HttpContext.Session.GetString("LastName");

            return View(model);
        }

        private double CalculateAverage(List<Grade> grades)
        {
            if (grades == null || !grades.Any()) return 0;

            var totalScore = grades.Sum(g => g.Value * g.Coefficient);
            var totalCoeff = grades.Sum(g => g.Coefficient);

            return totalCoeff == 0 ? 0 : Math.Round(totalScore / totalCoeff, 2);
        }
    }
}
