using baithi.Models;
using baithi.Data;
using System.Globalization;

namespace baithi.Services.Features;

// Quy định 1164/QĐ-MĐC ngày 02/12/2021, Điều 2, 5, 6 và Phụ lục 2–3.
public static class GradePolicy
{
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
    public static bool IsValidScore(decimal score) =>
        score is >= 0m and <= 10m && decimal.Round(score, 2) == score;

    public static bool Evaluate(ExamResult result)
    {
        if (!IsValidScore(result.Computer) || !IsValidScore(result.Speaking) ||
            !IsValidScore(result.Exam.ComputerMark) || result.Exam.ComputerMark == 0 ||
            !IsValidScore(result.Exam.SpeakingMark) || result.Exam.SpeakingMark == 0 ||
            (result.ComputerSourceId.HasValue && result.SpeakingSourceId.HasValue))
            throw new ArgumentOutOfRangeException(nameof(result));
        return result.ComputerPassed && result.SpeakingPassed;
    }

    public static bool IsValidOn(DateOnly date, DateOnly when) =>
        date <= when && when <= date.AddMonths(24);

    public static bool CanUse(ExamResult source, Exam target, int studentId, bool computer) =>
        source.StudentId == studentId && !source.Passed && source.Exam.Level == target.Level &&
        TextKey.Fold(source.Exam.Language) == TextKey.Fold(target.Language) &&
        source.Exam.ExamDate < target.ExamDate && target.ExamDate <= source.Exam.ExamDate.AddMonths(12) &&
        (computer ? source.ComputerPassed && source.ComputerSourceId == null :
                    source.SpeakingPassed && source.SpeakingSourceId == null);

    public static int RequiredLevel(int year, string program) =>
        program switch { "Quality" => 4, "Advanced" => 0, _ => year <= 2023 ? 2 : 3 };

    public static readonly Dictionary<string, string> EvidenceNames = new()
    {
        ["EnglishDegree"] = "Bằng ĐH/CĐ ngành Ngôn ngữ Anh",
        ["Foreign"] = "Sinh viên nước ngoài đang học tại trường",
        ["IELTS"] = "IELTS", ["TOEIC-LR"] = "TOEIC L&R", ["TOEIC-SW"] = "TOEIC S&W",
        ["ITP"] = "TOEFL ITP", ["IBT"] = "TOEFL iBT", ["APTIS"] = "APTIS",
        ["Cambridge"] = "Cambridge English Scale", ["HSK"] = "HSK (nhập cấp 1–6)",
        ["TOPIK-I"] = "TOPIK I", ["TOPIK-II"] = "TOPIK II", ["JLPT"] = "JLPT (N1–N5)",
        ["Equivalent"] = "Tương đương CT tiên tiến đã được công nhận"
    };

    public static bool ValidEvidenceScore(string type, string? value, out decimal score)
    {
        score = 0;
        if (type is "Foreign" or "EnglishDegree" or "Equivalent") return true;
        if (type == "JLPT") return value is "N1" or "N2" or "N3" or "N4" or "N5";
        if (!decimal.TryParse(value?.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out score) || score < 0) return false;
        if (type == "IELTS") return score <= 9 && score % .5m == 0;
        if (score % 1 != 0) return false;
        return type switch
        {
            "HSK" => score is >= 1 and <= 6,
            "TOEIC-LR" => score <= 990, "TOEIC-SW" => score <= 400, "ITP" => score <= 677,
            "IBT" => score <= 120, "Cambridge" => score <= 230,
            "APTIS" or "TOPIK-I" => score <= 200, "TOPIK-II" => score <= 300, _ => false
        };
    }

    public static bool Exempt(Student student, DateOnly when)
    {
        var type = student.EvidenceType;
        if (string.IsNullOrWhiteSpace(type) || string.IsNullOrWhiteSpace(student.EvidenceRef)) return false;
        if (type is "Foreign" or "EnglishDegree") return student.ProgramType != "Advanced";
        if (student.ValidUntil == null || student.ValidUntil < when ||
            !ValidEvidenceScore(type, student.EvidenceScore, out var value)) return false;
        if (student.ProgramType == "Advanced")
            return type switch
            {
                "IELTS" => value >= 5.5m, "TOEIC-LR" => value >= 660, "ITP" => value >= 550,
                "IBT" => value >= 65, "Equivalent" => true, _ => false
            };
        var level = student.RequiredLevel;
        decimal Min(decimal a2, decimal b1, decimal b2) => level switch { 2 => a2, 3 => b1, _ => b2 };
        return type switch
        {
            "IELTS" => value >= Min(4, 4, 5.5m),
            "TOEIC-LR" => value >= Min(400, 450, 600),
            "TOEIC-SW" => value >= Min(160, 190, 270),
            "ITP" => value >= Min(437, 450, 500),
            "IBT" => value >= Min(31, 45, 61),
            "APTIS" => value >= Min(66, 102, 153),
            "Cambridge" => value >= Min(120, 140, 160),
            "HSK" => value >= level,
            "TOPIK-I" => level == 2 && value >= 140,
            "TOPIK-II" => value >= Min(120, 120, 150),
            "JLPT" => 7 - (student.EvidenceScore![1] - '0') >= level,
            _ => false
        };
    }
}
