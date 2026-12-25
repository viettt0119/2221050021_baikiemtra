using baithi.Data;
using baithi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace baithi.Controllers;

public class HomeController(ExamDb db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var exams = await db.Exams.Include(e => e.Results).OrderByDescending(e => e.ExamDate).ToListAsync();
        var students = await db.Students.Include(s => s.Results).ThenInclude(r => r.Exam).ToListAsync();
        var summaries = exams.Select(e => new ExamSummary(e, e.Results.Count, e.Results.Count(r => r.Passed),
            e.Results.Count(r => r.CanReserve && r.Deadline >= Services.Features.GradePolicy.Today))).ToList();
        return View(new Report(summaries, students.Count, students.Count(s => s.Results.Any()),
            students.Count(s => s.Qualified), summaries.Sum(x => x.Count), students.Count(s => s.Exempt),
            students.Count(s => !s.Qualified && !s.Results.Any())));
    }

    [HttpGet]
    public IActionResult Guide() => View();

    [AllowAnonymous, IgnoreAntiforgeryToken]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = HttpContext.TraceIdentifier });
}
