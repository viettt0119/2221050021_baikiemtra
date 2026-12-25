using baithi.Models;
using baithi.Data;
using baithi.Services.Features;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.IO.Compression;

namespace baithi.Services;

public class ImportService(ExamDb db)
{
    public const int MaxRows = 500;
    public const int MaxBytes = 2 * 1024 * 1024;
    private static readonly string[] Headers = ["Mã sinh viên", "Nghe - Đọc - Viết", "Nói"];

    public static byte[] Template()
    {
        using var book = new XLWorkbook();
        var sheet = book.Worksheets.Add("Nhập điểm");
        for (var i = 0; i < Headers.Length; i++) sheet.Cell(1, i + 1).Value = Headers[i];
        sheet.Columns(1, 3).Width = 20;
        sheet.Column(1).Style.NumberFormat.Format = "@";
        sheet.Columns(2, 3).Style.NumberFormat.Format = "0.00";
        var header = sheet.Range("A1:C1");
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#15386B");
        header.Style.Font.FontColor = XLColor.White;
        header.Style.Font.Bold = true;
        sheet.SheetView.FreezeRows(1);
        using var output = new MemoryStream();
        book.SaveAs(output);
        return output.ToArray();
    }

    public static List<ImportLine> Read(Stream stream)
    {
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Read, true))
        {
            if (zip.Entries.Count > 100 || zip.Entries.Sum(x => x.Length) > 10 * 1024 * 1024 ||
                zip.Entries.Any(e => e.FullName.EndsWith(".bin", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("Tệp quá lớn hoặc chứa nội dung không hỗ trợ.");
        }
        stream.Position = 0;
        using var book = new XLWorkbook(stream);
        if (book.Worksheets.Count != 1) throw new InvalidDataException("Chỉ sử dụng một trang tính.");
        var sheet = book.Worksheet(1);
        var last = sheet.LastRowUsed()?.RowNumber() ?? 0;
        if (last > MaxRows + 1) throw new InvalidDataException("Chỉ nhập tối đa 500 dòng mỗi lần.");
        if (sheet.LastColumnUsed()?.ColumnNumber() != Headers.Length ||
            sheet.CellsUsed().Any(c => c.HasFormula) ||
            Headers.Where((h, i) => sheet.Cell(1, i + 1).GetString().Trim() != h).Any())
            throw new InvalidDataException("Giữ nguyên 3 cột của mẫu và chỉ nhập giá trị, không dùng công thức.");
        var lines = new List<ImportLine>();
        var seen = new HashSet<string>();
        for (var n = 2; n <= last; n++)
        {
            var row = sheet.Row(n);
            if (row.IsEmpty()) continue;
            var code = row.Cell(1).GetString().Trim().ToUpperInvariant();
            if (code.Length is < 4 or > 20 || !code.All(char.IsAsciiLetterOrDigit))
                throw new InvalidDataException($"Dòng {n} thiếu mã sinh viên hợp lệ.");
            if (!seen.Add(code)) throw new InvalidDataException($"Dòng {n} trùng mã {code} trong tệp.");

            decimal Score(int column)
            {
                var cell = row.Cell(column);
                var text = cell.GetString().Trim().Replace(',', '.');
                if (cell.DataType is not (XLDataType.Text or XLDataType.Number) ||
                    !decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var score) ||
                    !GradePolicy.IsValidScore(score))
                    throw new InvalidDataException($"Dòng {n}, cột {Headers[column - 1]} cần điểm từ 0 đến 10, tối đa 2 chữ số thập phân.");
                return score;
            }
            lines.Add(new ImportLine(n, code, Score(2), Score(3)));
        }
        if (lines.Count == 0) throw new InvalidDataException("Tệp chưa có điểm.");
        return lines;
    }

    public async Task<ImportPreview> ValidateAsync(int examId, List<ImportLine> lines, PendingImport? pending = null)
    {
        var exam = await db.Exams.FindAsync(examId);
        if (exam == null || exam.ExamDate > DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)))
            throw new InvalidDataException("Chọn một đợt thi đã diễn ra.");
        if (pending != null && (pending.ExamId != examId || pending.ExamVersion != exam.Version))
            throw new InvalidDataException("Đợt thi đã thay đổi. Hãy xem trước lại.");
        var codes = lines.Select(l => l.Code).ToArray();
        var students = await db.Students.Where(s => codes.Contains(s.Code)).ToDictionaryAsync(s => s.Code);
        var existing = (await db.Results.Where(r => r.ExamId == examId && codes.Contains(r.Student.Code))
            .Select(r => r.StudentId).ToListAsync()).ToHashSet();
        var rows = new List<ExamResult>();
        foreach (var line in lines)
        {
            if (!students.TryGetValue(line.Code, out var student))
                throw new InvalidDataException($"Dòng {line.Number} có mã {line.Code} chưa có hồ sơ.");
            if (pending != null && pending.Versions.GetValueOrDefault(line.Code) != student.Version)
                throw new InvalidDataException($"Hồ sơ {line.Code} đã thay đổi. Hãy xem trước lại.");
            if (existing.Contains(student.Id))
                throw new InvalidDataException($"Dòng {line.Number} có mã {line.Code} đã có điểm trong đợt thi.");
            if (student.BirthDate >= exam.ExamDate)
                throw new InvalidDataException($"Ngày sinh của {line.Code} phải trước ngày thi.");
            var result = new ExamResult
            {
                Student = student, Exam = exam, Computer = line.Computer, Speaking = line.Speaking
            };
            result.Passed = GradePolicy.Evaluate(result);
            rows.Add(result);
        }
        return new(exam, rows, Guid.NewGuid());
    }
}
