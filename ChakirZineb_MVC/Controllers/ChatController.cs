using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using studentapp.Data;
using studentapp.Models.Entities;
using studentapp.Services;

namespace studentapp.Controllers
{
    [Authorize]
    public class ChatController : Controller
    {
        private static readonly HttpClient Http = new();
        private readonly ApplicationDbContext _db;
        private readonly IConfiguration _config;
        private readonly ISchoolDataService _data;

        public ChatController(ApplicationDbContext db, IConfiguration config, ISchoolDataService data)
        {
            _db = db;
            _config = config;
            _data = data;
        }

        private string CurrentUser => $"{User.Claims.FirstOrDefault(c => c.Type.EndsWith("role"))?.Value}:{User.Identity?.Name}";

        // Start of the current login session (the session is cleared at logout)
        private DateTime SessionStart
        {
            get
            {
                var ticks = HttpContext.Session.GetString("ChatStart");
                if (ticks == null)
                {
                    ticks = DateTime.Now.Ticks.ToString();
                    HttpContext.Session.SetString("ChatStart", ticks);
                }
                return new DateTime(long.Parse(ticks));
            }
        }

        // Messages of the current session only; older ones stay in the database
        private List<MessageChat> SessionMessages()
        {
            var start = SessionStart;
            return _db.Messages.Where(m => m.Utilisateur == CurrentUser && m.Date >= start)
                .OrderBy(m => m.Date).ToList();
        }

        public IActionResult Index()
        {
            // Used by the page header in _Layout
            ViewBag.FirstName = HttpContext.Session.GetString("FirstName");
            ViewBag.LastName = HttpContext.Session.GetString("LastName");
            return View(SessionMessages());
        }
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(string question)
        {
            _ = SessionStart;
            if (!string.IsNullOrWhiteSpace(question) && question.Length <= 500)
            {
                _db.Messages.Add(new MessageChat
                {
                    Utilisateur = CurrentUser,
                    Question = question,
                    Reponse = await AskAsync(question)
                });
                await _db.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // Only the data the connected user is allowed to see (no access codes)
        private string BuildContext()
        {
            var students = _data.GetStudents();
            var id = HttpContext.Session.GetInt32("UserId") ?? -1;

            if (User.IsInRole("Student"))
                students = students.Where(s => s.Id == id).ToList();
            else if (User.IsInRole("Teacher"))
            {
                var classes = _data.GetTeacher(id)?.GetAssignedClassesList() ?? new();
                students = students.Where(s => classes.Contains(s.AssignedClass)).ToList();
            }
            else if (!User.IsInRole("Admin"))
                students = new();

            var courses = _data.GetCourses().ToDictionary(c => c.Id, c => c.Title);
            var lines = students.Select(s =>
            {
                var absences = string.Join("; ", _data.GetAbsencesByStudent(s.Id)
                    .Select(a => $"{a.Date} {a.CourseName}"));
                var grades = string.Join("; ", _data.GetAllGradesForStudent(s.Id)
                    .SelectMany(g => g.Value)
                    .Select(g => $"{courses.GetValueOrDefault(g.CourseId)} {g.Type}: {g.Value}"));
                return $"{s.FirstName} {s.LastName} ({s.AssignedClass}) | absences: {absences} | grades: {grades}";
            }).ToList();

            var myClasses = students.Select(s => s.AssignedClass).Distinct().ToList();
            var schedule = _data.GetSchedules()
                .Where(x => myClasses.Contains(x.ClassName))
                .Select(x => $"{x.ClassName} {x.Day} {x.StartTime}-{x.EndTime} {courses.GetValueOrDefault(x.CourseId)}");

            return $"Today is {DateTime.Today.DayOfWeek} {DateTime.Today:yyyy-MM-dd}.\n" +
                   $"Students:\n{string.Join("\n", lines)}\n" +
                   $"Weekly schedule (repeats every week):\n{string.Join("\n", schedule)}";
        }

        private async Task<string> AskAsync(string question)
        {
            var endpoint = _config["AzureOpenAI:Endpoint"];
            var key = _config["AzureOpenAI:Key"];
            var model = _config["AzureOpenAI:Deployment"];
            if (string.IsNullOrEmpty(endpoint) || string.IsNullOrEmpty(key))
                return "The assistant is not configured yet.";

            try
            {
                var messages = new List<object>
                {
                    new { role = "system", content =
                        "You are a school assistant. Reply in the user's language. Use only the data below. " +
                        "For 'tomorrow' or a weekday name, look up that weekday in the weekly schedule. " +
                        "A student with no absence recorded for a date is considered present.\n" + BuildContext() }
                };

                // Last successful exchanges of this session
                foreach (var m in SessionMessages()
                             .Where(m => !m.Reponse.StartsWith("The assistant") && !m.Reponse.StartsWith("Erreur"))
                             .TakeLast(5))
                {
                    messages.Add(new { role = "user", content = m.Question });
                    messages.Add(new { role = "assistant", content = m.Reponse });
                }
                messages.Add(new { role = "user", content = question });

                var request = new HttpRequestMessage(HttpMethod.Post,
                    $"{endpoint.TrimEnd('/')}/openai/v1/chat/completions");
                request.Headers.Add("api-key", key);
                request.Content = JsonContent.Create(new { model, messages });

                var response = await Http.SendAsync(request);
                response.EnsureSuccessStatusCode();
                var json = await response.Content.ReadFromJsonAsync<JsonElement>();
                return json.GetProperty("choices")[0].GetProperty("message")
                           .GetProperty("content").GetString() ?? "";
            }
            catch (Exception)
            {
                return "The assistant is unavailable.";
            }
        }
    }
}