using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.Globalization;

namespace baithi.Models;

public class ResultForm
{
    public int Id { get; set; }
    public Guid Version { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Chọn sinh viên.")]
    public int StudentId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Chọn đợt thi.")]
    public int ExamId { get; set; }
    [Display(Name = "Phần 1 · Nghe, Đọc, Viết")]
    public decimal? Computer { get; set; }
    [Display(Name = "Phần 2 · Nói")]
    public decimal? Speaking { get; set; }
    public int? ComputerSourceId { get; set; }
    public int? SpeakingSourceId { get; set; }
    [ValidateNever] public List<ExamResult> Sources { get; internal set; } = [];
    [ValidateNever] public List<Student> Students { get; internal set; } = [];
    [ValidateNever] public List<Exam> Exams { get; internal set; } = [];
}

public class ResultFilter
{
    public string? Q { get; set; }
    public int? StudentId { get; set; }
    public int? ExamId { get; set; }
    public string? Language { get; set; }
    public string? Status { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public bool Active => Q != null || ExamId != null || StudentId != null || Language != null || Status != null;

    public Dictionary<string, string> Routes(int? page = null, string? sort = null)
    {
        var values = new Dictionary<string, string?>
        {
            ["q"] = Q, ["studentId"] = StudentId?.ToString(), ["examId"] = ExamId?.ToString(),
            ["language"] = Language, ["status"] = Status, ["sort"] = sort ?? Sort,
            ["page"] = page?.ToString(), ["pageSize"] = PageSize.ToString()
        };
        return values.Where(x => x.Value != null).ToDictionary(x => x.Key, x => x.Value!);
    }
}

public record ResultsPage(ResultFilter Filter, List<ExamResult> Rows, List<Exam> Exams,
    List<string> Languages, Student? Student, int Total, int Passed, int Pages)
{
    public int Start => Total == 0 ? 0 : (Filter.Page - 1) * Filter.PageSize + 1;
    public int End => Total == 0 ? 0 : Start + Rows.Count - 1;
    public string PassRate => Total == 0 ? "—" : (100m * Passed / Total).ToString("0.#", CultureInfo.GetCultureInfo("vi-VN")) + "%";
}

public record ExamSummary(Exam Exam, int Count, int Passed, int Reserved);
public record Report(List<ExamSummary> Exams, int Students, int Attended, int Passed, int Attempts, int Exempt, int Missing);
