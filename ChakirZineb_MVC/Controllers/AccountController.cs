using Microsoft.AspNetCore.Mvc;
using studentapp.Models;
using studentapp.Services;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
namespace studentapp.Controllers
{
    public class AccountController : Controller
    {
        private readonly IFirebaseService _firebaseService;
        private readonly ISchoolDataService _dataService;
        private readonly ILogger<AccountController> _logger;

        public AccountController(IFirebaseService firebaseService, ISchoolDataService dataService, ILogger<AccountController> logger)
        {
            _firebaseService = firebaseService;
            _dataService = dataService;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Login(string? type)
        {
            // Clear any existing session
            HttpContext.Session.Clear();
            
            // Pass the login type from query parameter to the view
            if (!string.IsNullOrEmpty(type))
            {
                ViewBag.LoginType = type;
            }
            
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (string.IsNullOrEmpty(model.AccessCode))
            {
                ViewBag.Error = "Veuillez entrer un code d'accès";
                ViewBag.LoginType = model.LoginType;
                return View();
            }

            UserSession? session = null;

            switch (model.LoginType)
            {
                case "ADMIN":
                    if (model.AccessCode == "admin")
                    {
                        session = new UserSession
                        {
                            FirstName = "System",
                            LastName = "Administrateur",
                            Role = UserRole.Admin
                        };
                    }
                    break;

                case "TEACHER":
                    // Try Firebase first, with fallback to in-memory service
                    try
                    {
                        var firebaseTeacher = await _firebaseService.GetTeacherByAccessCodeAsync(model.AccessCode);
                        if (firebaseTeacher != null)
                        {
                            session = new UserSession
                            {
                                UserId = firebaseTeacher.Id,
                                FirstName = firebaseTeacher.FirstName,
                                LastName = firebaseTeacher.LastName,
                                Role = UserRole.Teacher,
                                AssignedSubject = firebaseTeacher.AssignedSubject,
                                AssignedClasses = firebaseTeacher.AssignedClasses
                            };
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Firebase connection failed for teacher login, falling back to in-memory service");
                    }

                    // Fallback to in-memory service if Firebase failed or returned null
                    if (session == null)
                    {
                        var teacher = _dataService.GetTeacherByAccessCode(model.AccessCode);
                        if (teacher != null)
                        {
                            session = new UserSession
                            {
                                UserId = teacher.Id,
                                FirstName = teacher.FirstName,
                                LastName = teacher.LastName,
                                Role = UserRole.Teacher,
                                AssignedSubject = teacher.AssignedSubject,
                                AssignedClasses = teacher.AssignedClasses
                            };
                        }
                    }
                    break;

                case "STUDENT":
                    // Try Firebase first, with fallback to in-memory service
                    try
                    {
                        var firebaseStudent = await _firebaseService.GetStudentByAccessCodeAsync(model.AccessCode);
                        if (firebaseStudent != null)
                        {
                            session = new UserSession
                            {
                                UserId = firebaseStudent.Id,
                                FirstName = firebaseStudent.FirstName,
                                LastName = firebaseStudent.LastName,
                                Role = UserRole.Student,
                                AssignedClass = firebaseStudent.AssignedClass
                            };
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Firebase connection failed for student login, falling back to in-memory service");
                    }

                    // Fallback to in-memory service if Firebase failed or returned null
                    if (session == null)
                    {
                        var student = _dataService.GetStudentByAccessCode(model.AccessCode);
                        if (student != null)
                        {
                            session = new UserSession
                            {
                                UserId = student.Id,
                                FirstName = student.FirstName,
                                LastName = student.LastName,
                                Role = UserRole.Student,
                                AssignedClass = student.AssignedClass
                            };
                        }
                    }
                    break;
            }

            if (session == null)
            {
                ViewBag.Error = "Code d'accès invalide";
                ViewBag.LoginType = model.LoginType;
                return View();
            }

            // Store session data
            HttpContext.Session.SetInt32("UserId", session.UserId ?? 0);
            HttpContext.Session.SetString("FirstName", session.FirstName);
            HttpContext.Session.SetString("LastName", session.LastName);
            HttpContext.Session.SetString("Role", session.Role.ToString());
            HttpContext.Session.SetString("AssignedSubject", session.AssignedSubject ?? "");
            HttpContext.Session.SetString("AssignedClass", session.AssignedClass ?? "");
            HttpContext.Session.SetString("AssignedClasses", session.AssignedClasses ?? "");

            // Create the authentication cookie
            var claims = new List<Claim>
            {
                new(ClaimTypes.Name, $"{session.FirstName} {session.LastName}"),
                new(ClaimTypes.Role, session.Role.ToString())
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(new ClaimsPrincipal(identity));



            // Redirect based on role
            return session.Role switch
            {
                UserRole.Admin => RedirectToAction("Dashboard", "Admin"),
                UserRole.Teacher => RedirectToAction("Dashboard", "Teacher"),
                UserRole.Student => RedirectToAction("Dashboard", "Student"),
                _ => RedirectToAction("Login")
            };
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync();
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}
