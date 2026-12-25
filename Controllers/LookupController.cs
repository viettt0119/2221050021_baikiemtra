using baithi.Data;
using baithi.Models;
using baithi.Services.Features;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace baithi.Controllers;

[AllowAnonymous]
public class LookupController(ExamDb db) : Controller
{
    [HttpGet]
    public Task<IActionResult> Index() => Page(null, null, false);

    [HttpPost, EnableRateLimiting("lookup")]
    public Task<IActionResult> Index([FromForm] string? code, [FromForm] int? examId) =>
        Page(code?.Trim().ToUpperInvariant(), examId, true);

    private async Task<IActionResult> Page(string? code, int? examId, bool submitted)
    {
        var today = GradePolicy.Today;
        var exams = await db.Exams.AsNoTracking().Where(e => e.ExamDate <= today)
            .OrderByDescending(e => e.ExamDate).ToListAsync();
        ExamResult? match = null;
        if (submitted && ModelState.IsValid && Request.Form["code"].Count == 1 && Request.Form["examId"].Count == 1 &&
            code is { Length: >= 4 and <= 20 } &&
            code.All(char.IsAsciiLetterOrDigit) && exams.Any(e => e.Id == examId))
        {
            match = await db.Results.AsNoTracking().Include(r => r.Exam).Include(r => r.Student)
                .SingleOrDefaultAsync(r => r.Student.Code == code && r.ExamId == examId);
        }
        return View("Index", new LookupPage(exams, code, examId, submitted, match));
    }
}
public record LookupPage(List<Exam> Exams, string? Code, int? ExamId, bool Submitted, ExamResult? Match);
