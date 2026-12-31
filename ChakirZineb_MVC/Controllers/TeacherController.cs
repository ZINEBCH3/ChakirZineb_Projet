using Microsoft.AspNetCore.Mvc;
using studentapp.Models;
using studentapp.Models.ViewModels;
using studentapp.Services;
using Microsoft.AspNetCore.Authorization;

namespace studentapp.Controllers
{
    [Authorize(Roles = "Teacher")]
    public class TeacherController : Controller
    {
        private readonly ISchoolDataService _dataService;

        public TeacherController(ISchoolDataService dataService)
        {
            _dataService = dataService;
        }

        private bool IsTeacher()
        {
            var role = HttpContext.Session.GetString("Role");
            return role == "Teacher";
        }

        private int GetTeacherId() => HttpContext.Session.GetInt32("UserId") ?? 0;
        
        // Get the assigned subject(s) as strings (e.g., "CS101 - Intro to Algorithms")
        private List<string> GetAssignedSubjects()
        {
            var assigned = HttpContext.Session.GetString("AssignedSubject") ?? "";
            if (string.IsNullOrWhiteSpace(assigned)) return new List<string>();
            return assigned.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        }
        
        // Get the assigned classes as a list
        private List<string> GetAssignedClasses()
        {
            var assignedClasses = HttpContext.Session.GetString("AssignedClasses") ?? "";
            if (string.IsNullOrEmpty(assignedClasses))
                return new List<string>();
            
            return assignedClasses.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        }
        
        // Convert assigned subject display names to course ids
        private List<int> GetAssignedCourseIds()
        {
            var subjects = GetAssignedSubjects();
            var courses = _data_service_GetCourses();
            var ids = new List<int>();
            foreach (var s in subjects)
            {
                var c = courses.FirstOrDefault(x => $"{x.Code} - {x.Title}" == s);
                if (c != null) ids.Add(c.Id);
            }
            return ids;
        }

        // Helper to get all courses (used internally)
        private List<Course> _data_service_GetCourses() => _dataService.GetCourses();

        public IActionResult Dashboard()
        {
            if (!IsTeacher()) return RedirectToAction("Login", "Account");

            ViewBag.FirstName = HttpContext.Session.GetString("FirstName");
            ViewBag.LastName = HttpContext.Session.GetString("LastName");
            ViewBag.SubjectTitle = string.Join(", ", GetAssignedSubjects());
            ViewBag.AssignedClasses = GetAssignedClasses();

            return View();
        }

        public IActionResult Gradebook(string selectedClass = "", int? selectedCourseId = null)
        {
            if (!IsTeacher()) return RedirectToAction("Login", "Account");

            var assignedSubjects = GetAssignedSubjects();
            var assignedClasses = GetAssignedClasses();
            var allCourses = _data_service_GetCourses();

            // Map assigned subjects to Course objects
            var teacherCourses = new List<Course>();
            foreach (var subj in assignedSubjects)
            {
                var course = allCourses.FirstOrDefault(c => $"{c.Code} - {c.Title}" == subj);
                if (course != null) teacherCourses.Add(course);
            }

            // Default to first assigned class if not specified or not valid
            if (string.IsNullOrEmpty(selectedClass) || !assignedClasses.Contains(selectedClass))
            {
                selectedClass = assignedClasses.FirstOrDefault() ?? "";
            }

            // Default to first assigned course if not specified or not valid
            if (!selectedCourseId.HasValue || !teacherCourses.Any(c => c.Id == selectedCourseId.Value))
            {
                selectedCourseId = teacherCourses.FirstOrDefault()?.Id ?? 0;
            }

            // Only get students from the selected class
            var students = _dataService.GetStudents()
                .Where(s => s.AssignedClass == selectedClass)
                .ToList();

            var studentGrades = new Dictionary<int, List<Grade>>();
            foreach (var student in students)
            {
                studentGrades[student.Id] = _dataService.GetGrades(student.Id, selectedCourseId ?? 0);
            }

            var model = new GradebookViewModel
            {
                Students = students,
                Courses = teacherCourses,
                SelectedCourseId = selectedCourseId ?? 0,
                StudentGrades = studentGrades,
                AssignedSubject = string.Join(", ", assignedSubjects),
                AssignedClasses = assignedClasses,
                SelectedClass = selectedClass
            };

            ViewBag.FirstName = HttpContext.Session.GetString("FirstName");
            ViewBag.LastName = HttpContext.Session.GetString("LastName");

            return View(model);
        }

        [HttpPost]
        public IActionResult SaveGrade(GradeEntryViewModel model, string selectedClass = "", int? selectedCourseId = null)
        {
            if (!IsTeacher()) return RedirectToAction("Login", "Account");

            var assignedCourseIds = GetAssignedCourseIds();
            var assignedClasses = GetAssignedClasses();

            // Verify the teacher is allowed to grade this course
            if (!assignedCourseIds.Contains(model.CourseId))
            {
                TempData["Error"] = "You are not authorized to grade this course";
                return RedirectToAction("Gradebook", new { selectedClass, selectedCourseId = selectedCourseId });
            }

            // Verify the student is in one of the teacher's assigned classes
            var student = _dataService.GetStudent(model.StudentId);
            if (student == null || !assignedClasses.Contains(student.AssignedClass))
            {
                TempData["Error"] = "You are not authorized to grade this student";
                return RedirectToAction("Gradebook", new { selectedClass, selectedCourseId = selectedCourseId });
            }

            _dataService.SaveGrades(model.StudentId, model.CourseId, model.ExamGrade, model.TpGrade);
            TempData["Success"] = "Grade saved successfully";

            return RedirectToAction("Gradebook", new { selectedClass, selectedCourseId = selectedCourseId });
        }

        public IActionResult Attendance(string selectedClass = "", string selectedDate = "")
        {
            if (!IsTeacher()) return RedirectToAction("Login", "Account");

            var assignedSubject = GetAssignedSubjects();
            var assignedClasses = GetAssignedClasses();
            var assignedCourseId = GetAssignedCourseIds().FirstOrDefault();
            
            // Only use the teacher's assigned classes, not all classes
            if (!assignedClasses.Any())
            {
                // No classes assigned to this teacher
                var emptyModel = new AttendanceViewModel
                {
                    Students = new List<Student>(),
                    Classes = new List<string>(),
                    SelectedClass = "",
                    SelectedDate = DateTime.Now.ToString("yyyy-MM-dd"),
                    SubjectTitle = string.Join(", ", assignedSubject),
                    SubjectId = assignedCourseId,
                    AbsentStudentIds = new List<int>()
                };
                
                ViewBag.FirstName = HttpContext.Session.GetString("FirstName");
                ViewBag.LastName = HttpContext.Session.GetString("LastName");
                ViewBag.NoClassesAssigned = true;
                
                return View(emptyModel);
            }
            
            // Default to first assigned class if not specified or not valid
            if (string.IsNullOrEmpty(selectedClass) || !assignedClasses.Contains(selectedClass))
            {
                selectedClass = assignedClasses.First();
            }

            if (string.IsNullOrEmpty(selectedDate))
            {
                selectedDate = DateTime.Now.ToString("yyyy-MM-dd");
            }

            var students = _dataService.GetStudents()
                .Where(s => s.AssignedClass == selectedClass)
                .ToList();

            var absences = _dataService.GetAbsences()
                .Where(a => a.Date == selectedDate && a.CourseId == assignedCourseId)
                .Select(a => a.StudentId)
                .ToList();

            var model = new AttendanceViewModel
            {
                Students = students,
                Classes = assignedClasses, // Only show assigned classes
                SelectedClass = selectedClass,
                SelectedDate = selectedDate,
                SubjectTitle = string.Join(", ", assignedSubject),
                SubjectId = assignedCourseId,
                AbsentStudentIds = absences
            };

            ViewBag.FirstName = HttpContext.Session.GetString("FirstName");
            ViewBag.LastName = HttpContext.Session.GetString("LastName");

            return View(model);
        }

        [HttpPost]
        public IActionResult ToggleAttendance(int studentId, string selectedClass, string selectedDate)
        {
            if (!IsTeacher()) return RedirectToAction("Login", "Account");

            var assignedSubject = GetAssignedSubjects();
            var assignedClasses = GetAssignedClasses();
            var assignedCourseId = GetAssignedCourseIds().FirstOrDefault();
            
            // Verify the class is one of the teacher's assigned classes
            if (!assignedClasses.Contains(selectedClass))
            {
                TempData["Error"] = "You are not authorized to mark attendance for this class";
                return RedirectToAction("Attendance");
            }
            
            // Verify the student is in the selected class
            var student = _dataService.GetStudent(studentId);
            if (student == null || student.AssignedClass != selectedClass)
            {
                TempData["Error"] = "Invalid student for this class";
                return RedirectToAction("Attendance", new { selectedClass, selectedDate });
            }

            _dataService.ToggleAbsence(studentId, selectedDate, assignedCourseId, string.Join(", ", assignedSubject));

            return RedirectToAction("Attendance", new { selectedClass, selectedDate });
        }

        public IActionResult Schedule()
        {
            if (!IsTeacher()) return RedirectToAction("Login", "Account");

            var assignedSubject = GetAssignedSubjects();
            var assignedCourseId = GetAssignedCourseIds().FirstOrDefault();
            var assignedClasses = GetAssignedClasses();
            
            // Get schedules for the teacher's assigned course (uses first assigned course)
            var schedules = _dataService.GetSchedulesByCourse(assignedCourseId)
                .Where(s => assignedClasses.Contains(s.ClassName)) // Only show schedules for assigned classes
                .ToList();

            ViewBag.FirstName = HttpContext.Session.GetString("FirstName");
            ViewBag.LastName = HttpContext.Session.GetString("LastName");
            ViewBag.SubjectTitle = string.Join(", ", assignedSubject);
            ViewBag.AssignedClasses = assignedClasses;

            return View(schedules);
        }
    }
}
