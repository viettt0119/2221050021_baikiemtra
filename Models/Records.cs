using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using baithi.Services.Features;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace baithi.Models;

public abstract class Record
{
    public int Id { get; set; }
    [ConcurrencyCheck] public Guid Version { get; set; } = Guid.NewGuid();
}

public class Student : Record
{
    [Display(Name = "Mã sinh viên"), Required(ErrorMessage = "Nhập mã sinh viên.")]
    [RegularExpression(@"[A-Za-z0-9]{4,20}", ErrorMessage = "Mã gồm 4–20 chữ cái không dấu hoặc chữ số.")]
    public string Code { get; set; } = "";

    [Display(Name = "Họ và tên"), Required(ErrorMessage = "Nhập họ tên.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Họ tên dài từ 2 đến 100 ký tự.")]
    public string FullName { get; set; } = "";

    [Display(Name = "Lớp"), Required(ErrorMessage = "Nhập lớp."), StringLength(60, ErrorMessage = "Lớp tối đa 60 ký tự.")]
    public string ClassName { get; set; } = "";

    [Display(Name = "Ngày sinh"), DataType(DataType.Date)]
    public DateOnly BirthDate { get; set; }
    [Display(Name = "Năm tốt nghiệp"), Range(1900, 2200, ErrorMessage = "Năm tốt nghiệp không hợp lệ.")]
    public int GraduationYear { get; set; } = GradePolicy.Today.Year;
    [Required, RegularExpression("Regular|Advanced|Quality", ErrorMessage = "Chọn chương trình đào tạo.")]
    public string ProgramType { get; set; } = "Regular";
    public string? EvidenceType { get; set; }
    [StringLength(100)] public string? EvidenceRef { get; set; }
    [StringLength(10)] public string? EvidenceScore { get; set; }
    public DateOnly? ValidUntil { get; set; }
    [NotMapped] public int RequiredLevel => GradePolicy.RequiredLevel(GraduationYear, ProgramType);
    [NotMapped] public string Target => ProgramType == "Advanced" ? "Chứng chỉ CT tiên tiến" : $"Bậc {RequiredLevel}";
    [NotMapped] public bool Exempt => GradePolicy.Exempt(this, GradePolicy.Today);
    [NotMapped] public bool Qualified => Exempt || (ProgramType != "Advanced" &&
        Results.Any(r => r.Current && r.Exam.Level >= RequiredLevel));
    public string SearchKey { get; internal set; } = "";
    [ValidateNever] public ICollection<ExamResult> Results { get; } = new List<ExamResult>();
}

public class Exam : Record
{
    [Display(Name = "Tên đợt thi"), Required(ErrorMessage = "Nhập tên đợt thi."), StringLength(100, ErrorMessage = "Tên tối đa 100 ký tự.")]
    public string Name { get; set; } = "";

    [Display(Name = "Ngoại ngữ"), Required(ErrorMessage = "Nhập ngoại ngữ."), StringLength(40, ErrorMessage = "Ngoại ngữ tối đa 40 ký tự.")]
    public string Language { get; set; } = "";

    [Display(Name = "Ngày thi"), DataType(DataType.Date)]
    public DateOnly ExamDate { get; set; }
    [Range(2, 6, ErrorMessage = "Chọn bậc từ 2 đến 6.")]
    public int Level { get; set; }
    [Display(Name = "Điểm đạt phần 1"), Range(typeof(decimal), "0.01", "10", ErrorMessage = "Điểm đạt phần 1 từ 0.01 đến 10.")]
    public decimal ComputerMark { get; set; }
    [Display(Name = "Điểm đạt phần 2"), Range(typeof(decimal), "0.01", "10", ErrorMessage = "Điểm đạt phần 2 từ 0.01 đến 10.")]
    public decimal SpeakingMark { get; set; }
    public string SearchKey { get; internal set; } = "";
    [ValidateNever] public ICollection<ExamResult> Results { get; } = new List<ExamResult>();
}

public class ExamResult : Record
{
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int ExamId { get; set; }
    public Exam Exam { get; set; } = null!;
    public decimal Computer { get; set; }
    public decimal Speaking { get; set; }
    public int? ComputerSourceId { get; set; }
    public int? SpeakingSourceId { get; set; }
    public bool Passed { get; internal set; }
    [NotMapped] public bool ComputerPassed => ComputerSourceId != null || Computer >= Exam.ComputerMark;
    [NotMapped] public bool SpeakingPassed => SpeakingSourceId != null || Speaking >= Exam.SpeakingMark;
    [NotMapped] public bool Current => Passed && GradePolicy.IsValidOn(Exam.ExamDate, GradePolicy.Today);
    [NotMapped] public DateOnly? Deadline => Passed ? Exam.ExamDate.AddMonths(24) :
        CanReserve ? Exam.ExamDate.AddMonths(12) : null;
    [NotMapped] public bool CanReserve => !Passed && ((ComputerPassed && ComputerSourceId == null) ||
        (SpeakingPassed && SpeakingSourceId == null));
    [NotMapped] public string State => Passed ? Current ? "Đạt" : "Hết hạn" : "Chưa đạt";
    public DateTime UpdatedAt { get; internal set; }
}
