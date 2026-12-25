using baithi.Services.Features;
using baithi.Data;
using baithi.Models;
using baithi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace baithi.Controllers;

public class ResultsController(ExamDb db, ResultQuery query) : Controller
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
    private const string Stale = "Kết quả đã được cập nhật ở cửa sổ khác. Hãy tải lại trước khi tiếp tục.";

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] ResultFilter filter)
    {
        if (!ModelState.IsValid) return BadRequest();
        return View(await query.PageAsync(filter));
    }

    [HttpGet]
    public async Task<IActionResult> Export([FromQuery] ResultFilter filter)
    {
        if (!ModelState.IsValid) return BadRequest();
        return File(await query.ExportAsync(filter),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"HUMG-Ket-qua-{Today:yyyyMMdd}.xlsx");
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var result = await db.Results.AsNoTracking().Include(r => r.Student).Include(r => r.Exam)
            .SingleOrDefaultAsync(r => r.Id == id);
        return result == null ? NotFound() : View(result);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int? id, int? studentId, int? examId, string? returnUrl)
    {
        if (!ModelState.IsValid) return BadRequest();
        if (!id.HasValue || id == 0)
            return await Form(new ResultForm { StudentId = studentId ?? 0, ExamId = examId ?? 0 }, returnUrl);
        var r = await db.Results.FindAsync(id);
        if (r == null) return NotFound();
        return await Form(new ResultForm
        {
            Id = r.Id, Version = r.Version, StudentId = r.StudentId, ExamId = r.ExamId,
            Computer = r.Computer, Speaking = r.Speaking, ComputerSourceId = r.ComputerSourceId, SpeakingSourceId = r.SpeakingSourceId
        }, returnUrl);
    }

    private async Task<ViewResult> Form(ResultForm model, string? returnUrl)
    {
        ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Index));
        model.Students = await db.Students.AsNoTracking().OrderBy(s => s.Code).ToListAsync();
        model.Exams = await db.Exams.AsNoTracking().Where(e => e.ExamDate <= Today)
            .OrderByDescending(e => e.ExamDate).ToListAsync();
        model.Sources = (await db.Results.AsNoTracking().Include(r => r.Exam)
            .Where(r => !r.Passed && r.Id != model.Id).ToListAsync()).Where(r => r.CanReserve).ToList();
        return View("Edit", model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit([FromRoute] int? id, [FromForm] ResultForm model, string? returnUrl)
    {
        if ((id ?? 0) != model.Id || model.Id < 0) return BadRequest();
        if (!ModelState.IsValid) return await Form(model, returnUrl);
        await using var transaction = await db.Database.BeginTransactionAsync();
        var student = await db.Students.FindAsync(model.StudentId);
        var exam = await db.Exams.FindAsync(model.ExamId);
        if (student == null) ModelState.AddModelError("StudentId", "Sinh viên không tồn tại.");
        if (exam == null || exam.ExamDate > Today)
            ModelState.AddModelError("ExamId", "Đợt thi không tồn tại hoặc chưa diễn ra.");
        else if (student?.BirthDate >= exam.ExamDate)
            ModelState.AddModelError("ExamId", "Ngày thi phải sau ngày sinh của sinh viên.");

        ExamResult? result;
        if (model.Id == 0)
        {
            if (await db.Results.AnyAsync(r => r.ExamId == model.ExamId && r.StudentId == model.StudentId))
                ModelState.AddModelError("", "Sinh viên đã có điểm trong đợt thi này. Hãy mở kết quả hiện có để sửa.");
            result = new ExamResult();
        }
        else
        {
            result = await db.Results.FindAsync(model.Id);
            if (result == null) return NotFound();
            if (result.StudentId != model.StudentId || result.ExamId != model.ExamId)
                return BadRequest("Không thể chuyển kết quả sang sinh viên hay đợt thi khác.");
            if (await HasDependents(model.Id))
                ModelState.AddModelError("", "Kết quả đang được bảo lưu ở đợt khác, không thể sửa.");
            if (result.Version != model.Version) ModelState.AddModelError("", Stale);
        }
        if (!ModelState.IsValid) return await Form(model, returnUrl);
        if (model.ComputerSourceId != null && model.SpeakingSourceId != null)
            ModelState.AddModelError("", "Chỉ bảo lưu một phần, cần thi phần còn lại.");
        async Task<decimal> Resolve(int? sourceId, decimal? score, bool computer)
        {
            if (sourceId == null)
            {
                if (score == null) ModelState.AddModelError(computer ? "Computer" : "Speaking", "Nhập điểm hoặc chọn phần được bảo lưu.");
                return score ?? 0;
            }
            var source = await db.Results.Include(r => r.Exam).SingleOrDefaultAsync(r => r.Id == sourceId);
            if (source == null || !GradePolicy.CanUse(source, exam!, model.StudentId, computer))
            {
                ModelState.AddModelError("", "Phần bảo lưu không hợp lệ. Kiểm tra sinh viên, ngoại ngữ, bậc và thời hạn 12 tháng.");
                return 0;
            }
            return computer ? source.Computer : source.Speaking;
        }
        var pc = await Resolve(model.ComputerSourceId, model.Computer, true);
        var oral = await Resolve(model.SpeakingSourceId, model.Speaking, false);
        if (!ModelState.IsValid) return await Form(model, returnUrl);
        result.Student = student!;
        result.Exam = exam!;
        result.ComputerSourceId = model.ComputerSourceId;
        result.SpeakingSourceId = model.SpeakingSourceId;
        result.Computer = pc;
        result.Speaking = oral;
        if (model.Id == 0) db.Results.Add(result);
        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", Stale);
            return await Form(model, returnUrl);
        }
        TempData["Success"] = $"Đã lưu điểm của {student!.FullName} · {exam!.Name} · {(result.Passed ? "Đạt" : "Chưa đạt")}.";
        return Back(returnUrl);
    }

    [HttpPost]
    public async Task<IActionResult> Delete([FromRoute] int id, Guid version, string? returnUrl)
    {
        var row = await db.Results.FindAsync(id);
        if (row == null) return NotFound();
        if (await HasDependents(id)) TempData["Error"] = "Không thể xóa điểm được bảo lưu ở đợt khác.";
        else if (row.Version != version) TempData["Error"] = Stale;
        else
        {
            db.Results.Remove(row);
            try
            {
                await db.SaveChangesAsync();
                TempData["Success"] = "Đã xóa kết quả thi.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = Stale;
            }
        }
        return Back(returnUrl);
    }

    private Task<bool> HasDependents(int id) =>
        db.Results.AnyAsync(r => r.ComputerSourceId == id || r.SpeakingSourceId == id);

    private IActionResult Back(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
}
