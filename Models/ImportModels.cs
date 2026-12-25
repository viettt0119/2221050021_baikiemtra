namespace baithi.Models;

public record ImportLine(int Number, string Code, decimal Computer, decimal Speaking);
public record PendingImport(Guid Id, DateTime Expires, int ExamId, Guid ExamVersion,
    List<ImportLine> Lines, Dictionary<string, Guid> Versions);
public record ImportPreview(Exam Exam, List<ExamResult> Rows, Guid Token);
