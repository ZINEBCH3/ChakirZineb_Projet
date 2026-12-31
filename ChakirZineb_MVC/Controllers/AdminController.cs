using Microsoft.AspNetCore.Mvc;
using studentapp.Models;
using studentapp.Models.ViewModels;
using studentapp.Services;
using Microsoft.AspNetCore.Authorization;
namespace studentapp.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly IFirebaseService _firebaseService;
        private readonly ISchoolDataService _dataService;
        private readonly ILogger<AdminController> _logger;

        public AdminController(IFirebaseService firebaseService, ISchoolDataService dataService, ILogger<AdminController> logger)
        {
            _firebaseService = firebaseService;
            _dataService = dataService;
            _logger = logger;
        }

        private bool IsAdmin()
        {
            var role = HttpContext.Session.GetString("Role");
            return role == "Admin";
        }

        public async Task<IActionResult> Dashboard()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            List<Student> students;
            List<Teacher> teachers;
            List<Schedule> schedules;
            bool usingLocalData = false;

            try
            {
                var studentsTask = _firebaseService.GetStudentsAsync();
                var teachersTask = _firebaseService.GetTeachersAsync();
                var schedulesTask = _firebaseService.GetSchedulesAsync();

                await Task.WhenAll(studentsTask, teachersTask, schedulesTask);

                students = await studentsTask;
                teachers = await teachersTask;
                schedules = await schedulesTask;

                if (!students.Any()) students = _dataService.GetStudents();
                if (!teachers.Any()) teachers = _dataService.GetTeachers();
                if (!schedules.Any()) schedules = _dataService.GetSchedules();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Firebase connection failed, using local data");
                students = _dataService.GetStudents();
                teachers = _dataService.GetTeachers();
                schedules = _dataService.GetSchedules();
                usingLocalData = true;
            }

            var model = new AdminDashboardViewModel
            {
                TotalStudents = students.Count,
                TotalTeachers = teachers.Count,
                ScheduledClasses = schedules.Count
            };

            if (usingLocalData)
            {
                TempData["Warning"] = "Firebase unavailable - showing local data";
            }

            ViewBag.FirstName = HttpContext.Session.GetString("FirstName");
            ViewBag.LastName = HttpContext.Session.GetString("LastName");

            return View(model);
        }

        public async Task<IActionResult> Users(int? editStudentId, int? editTeacherId)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            List<Student> students;
            List<Teacher> teachers;
            List<Course> courses;

            try
            {
                students = await _firebaseService.GetStudentsAsync();
                teachers = await _firebaseService.GetTeachersAsync();
                courses = await _firebaseService.GetCoursesAsync();

                if (!students.Any()) students = _dataService.GetStudents();
                if (!teachers.Any()) teachers = _dataService.GetTeachers();
                if (!courses.Any()) courses = _dataService.GetCourses();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Firebase connection failed, using local data");
                students = _dataService.GetStudents();
                teachers = _dataService.GetTeachers();
                courses = _dataService.GetCourses();
                TempData["Warning"] = "Firebase unavailable - showing local data";
            }

            var classes = _dataService.GetClasses();
            
            // Build class-to-courses mapping
            var classCourses = new Dictionary<string, List<Course>>();
            foreach (var className in classes)
            {
                classCourses[className] = _dataService.GetCoursesByClass(className);
            }

            var model = new UserManagementViewModel
            {
                Students = students,
                Teachers = teachers,
                Courses = courses,
                Classes = classes,
                ClassCourses = classCourses
            };

            if (editStudentId.HasValue)
            {
                model.EditingStudent = students.FirstOrDefault(s => s.Id == editStudentId.Value)
                    ?? _dataService.GetStudent(editStudentId.Value);
            }

            if (editTeacherId.HasValue)
            {
                model.EditingTeacher = teachers.FirstOrDefault(t => t.Id == editTeacherId.Value)
                    ?? _dataService.GetTeacher(editTeacherId.Value);
            }

            ViewBag.FirstName = HttpContext.Session.GetString("FirstName");
            ViewBag.LastName = HttpContext.Session.GetString("LastName");

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> CreateUser(CreateUserViewModel model)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (string.IsNullOrEmpty(model.FirstName) || string.IsNullOrEmpty(model.LastName))
            {
                TempData["Error"] = "First name and last name are required";
                return RedirectToAction("Users");
            }

            // Server-side validation
            if (ModelState[nameof(model.FirstName)]?.Errors.Count > 0 ||
                ModelState[nameof(model.LastName)]?.Errors.Count > 0)
            {
                TempData["Error"] = "Names must contain between 2 and 50 characters";
                return RedirectToAction("Users");
            }
            try
            {
                // Check if this is an update
                if (model.EditingId.HasValue && model.EditingId.Value > 0)
                {
                    if (model.UserType == "STUDENT")
                    {
                        var students = await _firebaseService.GetStudentsAsync();
                        var student = students.FirstOrDefault(s => s.Id == model.EditingId.Value);
                        
                        if (student == null)
                        {
                            student = _dataService.GetStudent(model.EditingId.Value);
                        }
                        
                        if (student != null)
                        {
                            student.FirstName = model.FirstName;
                            student.LastName = model.LastName;
                            student.Email = model.Email;
                            student.Matricule = model.Matricule;
                            student.AssignedClass = model.AssignedClass;
                            
                            _dataService.UpdateStudent(student);
                            
                            if (!string.IsNullOrEmpty(student.FirebaseDocId))
                            {
                                try
                                {
                                    await _firebaseService.UpdateStudentAsync(student.FirebaseDocId, student);
                                    _logger.LogInformation("Student updated in Firebase with ID: {FirebaseDocId}", student.FirebaseDocId);
                                }
                                catch (Exception ex)
                                {
                                    _logger.LogWarning(ex, "Failed to update student in Firebase");
                                }
                            }
                            
                            TempData["Success"] = "Student updated successfully";
                        }
                    }
                    else
                    {
                        var teachers = await _firebaseService.GetTeachersAsync();
                        var teacher = teachers.FirstOrDefault(t => t.Id == model.EditingId.Value);
                        
                        if (teacher == null)
                        {
                            teacher = _dataService.GetTeacher(model.EditingId.Value);
                        }
                        
                        if (teacher != null)
                        {
                            teacher.FirstName = model.FirstName;
                            teacher.LastName = model.LastName;
                            teacher.Email = model.Email;

                            // Store assigned subjects as comma-separated string if provided
                            if (model.TeacherAssignedSubjects != null && model.TeacherAssignedSubjects.Any())
                            {
                                teacher.AssignedSubject = string.Join(", ", model.TeacherAssignedSubjects);
                            }
                            else
                            {
                                teacher.AssignedSubject = model.AssignedSubject;
                            }

                            teacher.AssignedClasses = model.TeacherAssignedClasses != null && model.TeacherAssignedClasses.Any() 
                                ? string.Join(", ", model.TeacherAssignedClasses) 
                                : string.Empty;
                            
                            // Validate that the selected subjects exist in at least one of the assigned classes
                            if (!string.IsNullOrEmpty(teacher.AssignedSubject) && !string.IsNullOrEmpty(teacher.AssignedClasses))
                            {
                                var assignedClassesList = teacher.GetAssignedClassesList();
                                var subjectList = teacher.AssignedSubject.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
                                var subjectExistsInClasses = false;
                                
                                foreach (var cls in assignedClassesList)
                                {
                                    var classCoursesForClass = _dataService.GetCoursesByClass(cls);
                                    foreach (var subj in subjectList)
                                    {
                                        if (classCoursesForClass.Any(c => $"{c.Code} - {c.Title}" == subj))
                                        {
                                            subjectExistsInClasses = true;
                                            break;
                                        }
                                    }
                                    if (subjectExistsInClasses) break;
                                }
                                
                                if (!subjectExistsInClasses)
                                {
                                    TempData["Warning"] = "Warning: The selected subject(s) are not available in any of the assigned classes.";
                                }
                            }
                            
                            _dataService.UpdateTeacher(teacher);
                            
                            if (!string.IsNullOrEmpty(teacher.FirebaseDocId))
                            {
                                try
                                {
                                    await _firebaseService.UpdateTeacherAsync(teacher.FirebaseDocId, teacher);
                                    _logger.LogInformation("Teacher updated in Firebase with ID: {FirebaseDocId}", teacher.FirebaseDocId);
                                }
                                catch (Exception ex)
                                {
                                    _logger.LogWarning(ex, "Failed to update teacher in Firebase");
                                }
                            }
                            
                            TempData["Success"] = "Teacher updated successfully";
                        }
                    }
                }
                else
                {
                    // Create new user
                    if (model.UserType == "STUDENT")
                    {
                        var student = new Student
                        {
                            FirstName = model.FirstName,
                            LastName = model.LastName,
                            Email = model.Email,
                            Matricule = model.Matricule ?? $"{DateTime.Now.Year}-{new Random().Next(10000, 99999)}",
                            AssignedClass = model.AssignedClass
                        };

                        _dataService.AddStudent(student);
                        // Server-side validation
                        if (ModelState[nameof(model.FirstName)]?.Errors.Count > 0 ||
                            ModelState[nameof(model.LastName)]?.Errors.Count > 0)
                        {
                            TempData["Error"] = "Names must contain between 2 and 50 characters";
                            return RedirectToAction("Users");
                        }
                        try
                        {
                            var firebaseDocId = await _firebaseService.AddStudentAsync(student);
                            student.FirebaseDocId = firebaseDocId;
                            _logger.LogInformation("Student added to Firebase with ID: {FirebaseDocId}", firebaseDocId);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Failed to sync student to Firebase");
                        }

                        TempData["Success"] = $"Student created with access code: {student.AccessCode}";
                    }
                    else
                    {
                        var teacher = new Teacher
                        {
                            FirstName = model.FirstName,
                            LastName = model.LastName,
                            Email = model.Email,
                            // Use TeacherAssignedSubjects if provided (multiple), otherwise fall back to single AssignedSubject
                            AssignedSubject = model.TeacherAssignedSubjects != null && model.TeacherAssignedSubjects.Any()
                                ? string.Join(", ", model.TeacherAssignedSubjects)
                                : model.AssignedSubject,
                            AssignedClasses = model.TeacherAssignedClasses != null && model.TeacherAssignedClasses.Any() 
                                ? string.Join(", ", model.TeacherAssignedClasses) 
                                : string.Empty
                        };

                        // Validate that at least one of the selected subjects exists in the assigned classes
                        if (!string.IsNullOrEmpty(teacher.AssignedSubject) && !string.IsNullOrEmpty(teacher.AssignedClasses))
                        {
                            var assignedClassesList = teacher.GetAssignedClassesList();
                            var subjectList = teacher.AssignedSubject.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
                            var subjectExistsInClasses = false;
                            
                            foreach (var cls in assignedClassesList)
                            {
                                var classCoursesForClass = _dataService.GetCoursesByClass(cls);
                                foreach (var subj in subjectList)
                                {
                                    if (classCoursesForClass.Any(c => $"{c.Code} - {c.Title}" == subj))
                                    {
                                        subjectExistsInClasses = true;
                                        break;
                                    }
                                }
                                if (subjectExistsInClasses) break;
                            }
                            
                            if (!subjectExistsInClasses)
                            {
                                TempData["Warning"] = "Warning: The selected subject(s) are not available in any of the assigned classes.";
                            }
                        }

                        _dataService.AddTeacher(teacher);

                        try
                        {
                            var firebaseDocId = await _firebaseService.AddTeacherAsync(teacher);
                            teacher.FirebaseDocId = firebaseDocId;
                            _logger.LogInformation("Teacher added to Firebase with ID: {FirebaseDocId}", firebaseDocId);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Failed to sync teacher to Firebase");
                        }

                        var subjectDisplay = string.IsNullOrEmpty(teacher.AssignedSubject) ? "No Subject" : teacher.AssignedSubject;
                        var classesDisplay = string.IsNullOrEmpty(teacher.AssignedClasses) ? "No Classes" : teacher.AssignedClasses;
                        TempData["Success"] = $"Teacher created with access code: {teacher.AccessCode} (Subject: {subjectDisplay}, Classes: {classesDisplay})";
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error: {ex.Message}";
            }

            return RedirectToAction("Users");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteStudent(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            try
            {
                var students = await _firebaseService.GetStudentsAsync();
                var student = students.FirstOrDefault(s => s.Id == id);
                
                _dataService.DeleteStudent(id);
                
                if (student != null && !string.IsNullOrEmpty(student.FirebaseDocId))
                {
                    try
                    {
                        await _firebaseService.DeleteStudentAsync(student.FirebaseDocId);
                        _logger.LogInformation("Student deleted from Firebase with ID: {FirebaseDocId}", student.FirebaseDocId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to delete student from Firebase with ID: {FirebaseDocId}", student.FirebaseDocId);
                    }
                }
                
                TempData["Success"] = "Student deleted successfully";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error deleting: {ex.Message}";
            }
            
            return RedirectToAction("Users");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteTeacher(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            try
            {
                var teachers = await _firebaseService.GetTeachersAsync();
                var teacher = teachers.FirstOrDefault(t => t.Id == id);
                
                _dataService.DeleteTeacher(id);
                
                if (teacher != null && !string.IsNullOrEmpty(teacher.FirebaseDocId))
                {
                    try
                    {
                        await _firebaseService.DeleteTeacherAsync(teacher.FirebaseDocId);
                        _logger.LogInformation("Teacher deleted from Firebase with ID: {FirebaseDocId}", teacher.FirebaseDocId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to delete teacher from Firebase with ID: {FirebaseDocId}", teacher.FirebaseDocId);
                    }
                }
                
                TempData["Success"] = "Teacher deleted successfully";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error deleting: {ex.Message}";
            }
            
            return RedirectToAction("Users");
        }

        public async Task<IActionResult> Scheduling(string viewMode = "CLASS", string selectedClass = "", int? selectedTeacherId = null)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var classes = _dataService.GetClasses();
            List<Teacher> teachers;
            List<Schedule> schedules = new List<Schedule>();
            List<Course> courses;

            try
            {
                teachers = await _firebaseService.GetTeachersAsync();
                if (!teachers.Any()) teachers = _dataService.GetTeachers();
                
                courses = await _firebaseService.GetCoursesAsync();
                if (!courses.Any()) courses = _dataService.GetCourses();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Firebase connection failed, using local data");
                teachers = _dataService.GetTeachers();
                courses = _dataService.GetCourses();
            }

            if (string.IsNullOrEmpty(selectedClass) && classes.Any())
            {
                selectedClass = classes.First();
            }

            if (!selectedTeacherId.HasValue && teachers.Any())
            {
                selectedTeacherId = teachers.First().Id;
            }

            // Get courses available for the selected class
            var classCourses = _dataService.GetCoursesByClass(selectedClass);

            if (viewMode == "CLASS")
            {
                try
                {
                    schedules = await _firebaseService.GetSchedulesByClassAsync(selectedClass);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to get schedules from Firebase");
                }
                
                if (!schedules.Any())
                {
                    schedules = _dataService.GetSchedulesByClass(selectedClass);
                }
            }
            else
            {
                var teacher = teachers.FirstOrDefault(t => t.Id == selectedTeacherId);
                if (!string.IsNullOrEmpty(teacher?.AssignedSubject))
                {
                    // Support multiple assigned subjects (comma-separated)
                    var assignedSubjects = teacher.AssignedSubject.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .Select(s => s.Trim()).ToList();

                    var courseIds = courses
                        .Where(c => assignedSubjects.Contains($"{c.Code} - {c.Title}"))
                        .Select(c => c.Id)
                        .ToList();

                    if (courseIds.Any())
                    {
                        try
                        {
                            var allSchedules = await _firebaseService.GetSchedulesAsync();
                            schedules = allSchedules.Where(s => courseIds.Contains(s.CourseId)).ToList();
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Failed to get schedules from Firebase");
                        }
                        
                        if (!schedules.Any())
                        {
                            schedules = _dataService.GetSchedules().Where(s => courseIds.Contains(s.CourseId)).ToList();
                        }
                    }
                }
            }

            // Populate Course navigation property for display
            foreach (var schedule in schedules)
            {
                schedule.Course = courses.FirstOrDefault(c => c.Id == schedule.CourseId);
            }

            var model = new ScheduleManagementViewModel
            {
                Schedules = schedules,
                Teachers = teachers,
                Courses = courses,
                Classes = classes,
                ViewMode = viewMode,
                SelectedClass = selectedClass,
                SelectedTeacherId = selectedTeacherId,
                ClassCourses = classCourses
            };

            ViewBag.FirstName = HttpContext.Session.GetString("FirstName");
            ViewBag.LastName = HttpContext.Session.GetString("LastName");

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> CreateSchedule(CreateScheduleViewModel model)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (string.IsNullOrEmpty(model.Room))
            {
                TempData["Error"] = "Room is required";
                return RedirectToAction("Scheduling", new { viewMode = model.ViewMode });
            }


           
            try
            {
                var schedule = new Schedule
                {
                    Day = model.Day,
                    StartTime = model.StartTime,
                    EndTime = model.EndTime,
                    Room = model.Room,
                    ClassName = model.TargetClass,
                    CourseId = model.CourseId
                };

                if (model.ViewMode != "CLASS")
                {
                    // Teacher mode - get the course from teacher's assigned subject
                    var teacher = _dataService.GetTeacher(model.TeacherId ?? 0);
                    
                    if (teacher == null)
                    {
                        TempData["Error"] = "Teacher not found";
                        return RedirectToAction("Scheduling", new { viewMode = model.ViewMode });
                    }
                    
                    if (string.IsNullOrEmpty(teacher.AssignedSubject))
                    {
                        TempData["Error"] = "Teacher must have an assigned subject";
                        return RedirectToAction("Scheduling", new { viewMode = model.ViewMode });
                    }
                    
                    // Verify the target class is one of the teacher's assigned classes
                    var teacherClasses = teacher.GetAssignedClassesList();
                    if (!teacherClasses.Contains(model.TargetClass))
                    {
                        TempData["Error"] = "Teacher is not assigned to this class";
                        return RedirectToAction("Scheduling", new { viewMode = model.ViewMode, selectedTeacherId = model.TeacherId });
                    }
                    
                    var courses = _dataService.GetCourses();
                    var course = courses.FirstOrDefault(c => $"{c.Code} - {c.Title}" == teacher.AssignedSubject);
                    if (course == null)
                    {
                        TempData["Error"] = "Could not find course for teacher's subject";
                        return RedirectToAction("Scheduling", new { viewMode = model.ViewMode, selectedTeacherId = model.TeacherId });
                    }
                    
                    schedule.CourseId = course.Id;
                    
                    // Verify the teacher's subject is available in the target class
                    if (!_dataService.IsCoursInClass(course.Id, model.TargetClass))
                    {
                        TempData["Error"] = $"The subject '{teacher.AssignedSubject}' is not available for class '{model.TargetClass}'";
                        return RedirectToAction("Scheduling", new { viewMode = model.ViewMode, selectedTeacherId = model.TeacherId });
                    }
                }
                else
                {
                    // Class mode - validate that the selected course is available for the class
                    if (!_dataService.IsCoursInClass(model.CourseId, model.TargetClass))
                    {
                        TempData["Error"] = "The selected course is not available for this class";
                        return RedirectToAction("Scheduling", new { viewMode = model.ViewMode, selectedClass = model.TargetClass });
                    }
                }

                _dataService.AddSchedule(schedule);

                try
                {
                    var firebaseDocId = await _firebaseService.AddScheduleAsync(schedule);
                    schedule.FirebaseDocId = firebaseDocId;
                    _logger.LogInformation("Schedule added to Firebase with ID: {FirebaseDocId}", firebaseDocId);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to sync schedule to Firebase");
                }

                TempData["Success"] = "Schedule added successfully";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error: {ex.Message}";
            }

            return RedirectToAction("Scheduling", new { viewMode = model.ViewMode, selectedClass = model.TargetClass, selectedTeacherId = model.TeacherId });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteSchedule(string firebaseDocId, int id, string viewMode, string selectedClass, int? selectedTeacherId)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            try
            {
                _dataService.DeleteSchedule(id);
                
                if (!string.IsNullOrEmpty(firebaseDocId))
                {
                    try
                    {
                        await _firebaseService.DeleteScheduleAsync(firebaseDocId);
                        _logger.LogInformation("Schedule deleted from Firebase with ID: {FirebaseDocId}", firebaseDocId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to delete schedule from Firebase with ID: {FirebaseDocId}", firebaseDocId);
                    }
                }
                
                TempData["Success"] = "Schedule deleted successfully";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error: {ex.Message}";
            }

            return RedirectToAction("Scheduling", new { viewMode, selectedClass, selectedTeacherId });
        }
    }
}
