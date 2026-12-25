using baithi.Models;
using baithi.Services.Features;

namespace App.Tests;

public class GradePolicyTests
{
    private static Exam ExamAt(DateOnly date) => new()
        { ExamDate = date, Level = 3, Language = "Tiếng Anh", ComputerMark = 5, SpeakingMark = 6 };
    private static readonly DateOnly Start = new(2024, 2, 29);

    [Theory]
    [InlineData(0, true)]
    [InlineData(10, true)]
    [InlineData(9.99, true)]
    [InlineData(-0.01, false)]
    [InlineData(10.01, false)]
    [InlineData(1.111, false)]
    public void ValidatesPrecisionAndRange(decimal value, bool valid) =>
        Assert.Equal(valid, GradePolicy.IsValidScore(value));

    [Theory]
    [InlineData(5, 6, true)]
    [InlineData(10, 5.99, false)]
    [InlineData(4.99, 10, false)]
    public void BothPartsRequired(decimal pc, decimal oral, bool expected) =>
        Assert.Equal(expected, GradePolicy.Evaluate(new ExamResult { Exam = ExamAt(Start), Computer = pc, Speaking = oral }));

    [Fact]
    public void ReservationBoundaryAndScope()
    {
        var result = new ExamResult { StudentId = 1, Exam = ExamAt(Start), Computer = 8, Speaking = 3 };
        var target = ExamAt(Start.AddMonths(12));
        Assert.True(GradePolicy.CanUse(result, target, 1, true));
        Assert.False(GradePolicy.CanUse(result, target, 1, false));
        Assert.False(GradePolicy.CanUse(result, target, 2, true));
        Assert.False(GradePolicy.CanUse(result, ExamAt(target.ExamDate.AddDays(1)), 1, true));
        target.Level = 4;
        Assert.False(GradePolicy.CanUse(result, target, 1, true));
        target.Level = 3;
        result.ComputerSourceId = 2;
        Assert.False(GradePolicy.CanUse(result, target, 1, true));
    }

    [Fact]
    public void ValidityBoundary()
    {
        Assert.True(GradePolicy.IsValidOn(Start, new DateOnly(2026, 2, 28)));
        Assert.False(GradePolicy.IsValidOn(Start, new DateOnly(2026, 3, 1)));
    }

    [Theory]
    [InlineData(2023,"Regular","TOEIC-LR","400",true)]
    [InlineData(2024,"Regular","TOEIC-LR","400",false)]
    [InlineData(2024,"Regular","TOEIC-LR","450",true)]
    [InlineData(2026,"Quality","IELTS","5.5",true)]
    [InlineData(2026,"Quality","IELTS","5",false)]
    [InlineData(2026,"Advanced","TOEIC-LR","659",false)]
    [InlineData(2026,"Advanced","TOEIC-LR","660",true)]
    [InlineData(2026,"Advanced","ITP","550",true)]
    [InlineData(2026,"Advanced","IBT","65",true)]
    [InlineData(2026,"Regular","HSK","3",true)]
    [InlineData(2026,"Regular","JLPT","N5",false)]
    [InlineData(2026,"Regular","TOPIK-II","120",true)]
    public void Evidence(int year, string program, string type, string score, bool expected)
    {
        var s = new Student { GraduationYear = year, ProgramType = program, EvidenceType = type,
            EvidenceScore = score, EvidenceRef = "TEST", ValidUntil = Start };
        Assert.Equal(expected, GradePolicy.Exempt(s, Start));
        Assert.False(GradePolicy.Exempt(s, Start.AddDays(1)));
    }
}
