using baithi.Services.Features;
using baithi.Data;
using baithi.Models;
using Microsoft.EntityFrameworkCore;

namespace baithi.Controllers;

public class StudentsController(ExamDb db) : CatalogController<Student>(db)
{
    protected override string Label => "sinh viên";
    protected override IQueryable<Student> Search(string key) => Db.Students.Include(x => x.Results).ThenInclude(r => r.Exam)
        .Where(x => x.SearchKey.Contains(key)).OrderBy(x => x.Code);
    protected override Task<bool> InUse(int id) => Db.Results.AnyAsync(x => x.StudentId == id);

    protected override async Task ValidateAsync(Student input)
    {
        if (input.GraduationYear <= input.BirthDate.Year)
            ModelState.AddModelError("GraduationYear", "Năm tốt nghiệp phải sau năm sinh.");
        if (input.EvidenceType == null)
        {
            input.EvidenceRef = null;
            input.EvidenceScore = null;
            input.ValidUntil = null;
        }
        else
        {
            input.EvidenceScore = input.EvidenceScore?.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(input.EvidenceRef))
                ModelState.AddModelError("EvidenceRef", "Nhập số hiệu hồ sơ đã đối chiếu.");
            if (!GradePolicy.ValidEvidenceScore(input.EvidenceType, input.EvidenceScore, out _))
                ModelState.AddModelError("EvidenceScore", "Điểm hoặc cấp chứng chỉ không hợp lệ.");
            if (input.EvidenceType is not ("Foreign" or "EnglishDegree") && input.ValidUntil == null)
                ModelState.AddModelError("ValidUntil", "Nhập ngày hết hạn minh chứng.");
        }
        var code = input.Code.ToUpperInvariant();
        if (await Db.Students.AnyAsync(x => x.Code == code && x.Id != input.Id))
            ModelState.AddModelError(nameof(input.Code), "Mã sinh viên này đã tồn tại.");
        if (TextKey.Clean(input.FullName).Count(char.IsLetter) < 2 ||
            !System.Text.RegularExpressions.Regex.IsMatch(input.FullName, @"^[\p{L}\p{M} .’'-]+$"))
            ModelState.AddModelError(nameof(input.FullName), "Nhập họ tên sinh viên.");
        if (input.BirthDate.Year < 1900 || input.BirthDate >= Today ||
            await Db.Results.AnyAsync(x => x.StudentId == input.Id && x.Exam.ExamDate <= input.BirthDate))
            ModelState.AddModelError(nameof(input.BirthDate), "Ngày sinh phải từ năm 1900, trước hôm nay và trước ngày thi.");
    }
}
