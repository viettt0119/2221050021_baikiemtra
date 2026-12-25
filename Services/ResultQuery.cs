using baithi.Data;
using baithi.Models;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;

namespace baithi.Services;

public class ResultQuery(ExamDb db)
{
    private IQueryable<ExamResult> Filter(ResultFilter f)
    {
        var query = db.Results.AsNoTracking().Include(r => r.Student).Include(r => r.Exam).AsQueryable();
        f.Q = string.IsNullOrWhiteSpace(f.Q) ? null : TextKey.Clean(f.Q);
        if (f.Q != null)
        {
            var key = TextKey.Fold(f.Q);
            query = query.Where(r => r.Student.SearchKey.Contains(key));
        }
        if (f.StudentId != null) query = query.Where(r => r.StudentId == f.StudentId);
        if (f.ExamId != null) query = query.Where(r => r.ExamId == f.ExamId);
        if (!string.IsNullOrWhiteSpace(f.Language)) query = query.Where(r => r.Exam.Language == f.Language);
        var today = Features.GradePolicy.Today;
        // Tính ngày biên bằng DateOnly để thống nhất cả ngày nhuận với phiếu kết quả.
        DateOnly Earliest(int months)
        {
            var boundary = today.AddMonths(-months);
            return boundary.AddMonths(months) < today ? boundary.AddDays(1) : boundary;
        }
        var validFrom = Earliest(24);
        var reserveFrom = Earliest(12);
        if (f.Status == "pass") query = query.Where(r => r.Passed && r.Exam.ExamDate >= validFrom);
        if (f.Status == "expired") query = query.Where(r => r.Passed && r.Exam.ExamDate < validFrom);
        if (f.Status == "fail") query = query.Where(r => !r.Passed);
        if (f.Status == "reserve") query = query.Where(r => !r.Passed && r.Exam.ExamDate >= reserveFrom &&
            ((r.ComputerSourceId == null && r.Computer >= r.Exam.ComputerMark) ||
             (r.SpeakingSourceId == null && r.Speaking >= r.Exam.SpeakingMark)));
        var sorted = f.Sort switch
        {
            "high" => query.OrderByDescending(r => r.Computer),
            "low" => query.OrderBy(r => r.Computer),
            "code" => query.OrderBy(r => r.Student.Code),
            "oldest" => query.OrderBy(r => r.Exam.ExamDate),
            _ => query.OrderByDescending(r => r.Exam.ExamDate)
        };
        return sorted.ThenBy(r => r.Student.Code).ThenByDescending(r => r.Id);
    }

    public async Task<ResultsPage> PageAsync(ResultFilter f)
    {
        var query = Filter(f);
        f.PageSize = f.PageSize is 20 or 50 ? f.PageSize : 10;
        var total = await query.CountAsync();
        var passed = await query.CountAsync(r => r.Passed);
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)f.PageSize));
        f.Page = Math.Clamp(f.Page, 1, pages);
        var rows = await query.Skip((f.Page - 1) * f.PageSize).Take(f.PageSize).ToListAsync();
        var exams = await db.Exams.AsNoTracking().OrderByDescending(e => e.ExamDate).ToListAsync();
        var languages = exams.Select(e => e.Language).Distinct().Order().ToList();
        var student = f.StudentId.HasValue ? await db.Students.FindAsync(f.StudentId) : null;
        return new(f, rows, exams, languages, student, total, passed, pages);
    }

    public async Task<byte[]> ExportAsync(ResultFilter f)
    {
        var rows = await Filter(f).ToListAsync();
        using var book = new XLWorkbook();
        var sheet = book.Worksheets.Add("Kết quả");
        string[] headers = ["Mã sinh viên", "Họ và tên", "Lớp", "Đợt thi", "Ngày thi", "Ngoại ngữ", "Bậc", "Nghe - Đọc - Viết",
            "Nói", "Đạt phần 1", "Đạt phần 2", "Kết quả", "Hạn kết quả / bảo lưu", "Nguồn bảo lưu"];
        for (var i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];
        var n = 1;
        foreach (var r in rows)
        {
            n++;
            XLCellValue[] values = [r.Student.Code, r.Student.FullName, r.Student.ClassName, r.Exam.Name,
                r.Exam.ExamDate.ToDateTime(TimeOnly.MinValue), r.Exam.Language, r.Exam.Level, r.Computer, r.Speaking,
                r.Exam.ComputerMark, r.Exam.SpeakingMark, r.State, r.Deadline?.ToString("dd/MM/yyyy") ?? "",
                r.ComputerSourceId != null ? $"Phần 1 · #{r.ComputerSourceId}" : r.SpeakingSourceId != null ? $"Phần 2 · #{r.SpeakingSourceId}" : ""];
            for (var i = 0; i < values.Length; i++) sheet.Cell(n, i + 1).Value = values[i];
            sheet.Cell(n, 12).Style.Font.FontColor = XLColor.FromHtml(r.Passed ? "#087753" : "#BE3A36");
        }
        sheet.Range(1, 1, 1, headers.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#15386B");
        sheet.Row(1).Style.Font.SetBold().Font.FontColor = XLColor.White;
        sheet.Row(1).Height = 24;
        sheet.Columns(1, headers.Length).Width = 17;
        sheet.Column(2).Width = 32;
        sheet.Column(4).Width = 27;
        sheet.Column(5).Style.DateFormat.Format = "dd/mm/yyyy";
        sheet.Columns(8, 14).Width = 24;
        sheet.Columns(8, 11).Style.NumberFormat.Format = "0.00";
        sheet.SheetView.FreezeRows(1);
        if (n > 1) sheet.Range(1, 1, n, headers.Length).SetAutoFilter();
        using var stream = new MemoryStream();
        book.SaveAs(stream);
        return stream.ToArray();
    }
}
