using baithi.Data;
using baithi.Models;
using baithi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace baithi.Controllers;

public class ImportController(ExamDb db, ImportService service) : Controller
{
    private const string SessionKey = "PendingGrades";

    [HttpGet]
    public async Task<IActionResult> Index(int? examId) => await Upload(examId);

    private async Task<IActionResult> Upload(int? examId)
    {
        ViewBag.ExamId = examId;
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        return View("Index", await db.Exams.AsNoTracking().Where(e => e.ExamDate <= today)
            .OrderByDescending(e => e.ExamDate).ToListAsync());
    }

    [HttpGet]
    public IActionResult Template() => File(ImportService.Template(),
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "HUMG-Mau-nhap-diem.xlsx");

    [HttpPost, RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<IActionResult> Preview(int examId, IFormFile? file)
    {
        HttpContext.Session.Remove(SessionKey);
        if (file is not { Length: > 0 and <= ImportService.MaxBytes } ||
            !string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError("", "Chọn một tệp Excel .xlsx tối đa 2 MB.");
            return await Upload(examId);
        }
        List<ImportLine> lines;
        try
        {
            using var input = new MemoryStream();
            await file.CopyToAsync(input);
            input.Position = 0;
            lines = ImportService.Read(input);
        }
        catch (Exception e) when (e is not OutOfMemoryException and not OperationCanceledException)
        {
            var message = e is InvalidDataException && e.Message.StartsWith("Dòng ") ? e.Message :
                "Không đọc được dữ liệu. Kiểm tra mẫu, độ dài, 3 cột và không dùng công thức.";
            ModelState.AddModelError("", message);
            return await Upload(examId);
        }
        try
        {
            var preview = await service.ValidateAsync(examId, lines);
            var pending = new PendingImport(preview.Token, DateTime.UtcNow.AddMinutes(10), examId,
                preview.Exam.Version, lines, preview.Rows.ToDictionary(r => r.Student.Code, r => r.Student.Version));
            HttpContext.Session.SetString(SessionKey, JsonSerializer.Serialize(pending));
            return View("Preview", preview);
        }
        catch (InvalidDataException e)
        {
            ModelState.AddModelError("", e.Message);
            return await Upload(examId);
        }
    }

    [HttpPost]
    public async Task<IActionResult> Confirm(Guid token)
    {
        var json = HttpContext.Session.GetString(SessionKey);
        var pending = json == null ? null : JsonSerializer.Deserialize<PendingImport>(json);
        if (pending == null || pending.Id != token || pending.Expires < DateTime.UtcNow)
        {
            TempData["Error"] = "Bản xem trước không còn hiệu lực. Hãy chọn lại tệp.";
            return RedirectToAction(nameof(Index));
        }
        HttpContext.Session.Remove(SessionKey);
        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            var checkedRows = await service.ValidateAsync(pending.ExamId, pending.Lines, pending);
            db.Results.AddRange(checkedRows.Rows);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["Success"] = $"Đã nhập {checkedRows.Rows.Count} kết quả thi từ Excel.";
            return RedirectToAction("Index", "Results", new { examId = pending.ExamId });
        }
        catch (Exception ex) when (ex is InvalidDataException or DbUpdateException)
        {
            TempData["Error"] = ex is InvalidDataException ? ex.Message : "Dữ liệu đã thay đổi. Không có dòng nào được nhập.";
            return RedirectToAction(nameof(Index), new { examId = pending.ExamId });
        }
    }
}
