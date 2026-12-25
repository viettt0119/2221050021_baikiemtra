using baithi.Models;
using Microsoft.EntityFrameworkCore;

namespace baithi.Data;

public class SeedMarker
{
    public int Id { get; set; }
}

public static class DemoData
{
    public static async Task InitializeAsync(ExamDb db)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.SeedMarkers.AnyAsync() || await db.Students.AnyAsync() || await db.Exams.AnyAsync()) return;
        db.SeedMarkers.Add(new SeedMarker());
        string[] names = [
            "Nguyễn Minh Anh", "Trần Đức Huy", "Lê Thu Hà", "Phạm Quang Minh", "Hoàng Hải Yến",
            "Đỗ Văn Nam", "Vũ Khánh Linh", "Bùi Tiến Đạt", "Đặng Ngọc Mai", "Ngô Anh Tuấn",
            "Võ Thị Hương", "Trịnh Hoàng Sơn", "Đinh Thanh Tâm", "Nguyễn Quốc Khánh", "Trần Mỹ Duyên",
            "Đào Phương Thảo", "Hà Gia Bảo", "Phan Việt Hoàng", "Lê Minh Ngọc", "Tạ Tuấn Kiệt",
            "Lương Thanh Hà", "Mai Văn Long", "Nguyễn Thùy Chi", "Phạm Ngọc Ánh", "Đỗ Nhật Minh",
            "Vũ Lan Anh", "Trần Phương Nam", "Lê Hồng Nhung", "Phạm Văn Dũng", "Đặng Thành Trung",
            "Nguyễn Bảo Trâm", "Trần Minh Khang", "Hoàng Thu Trang", "Lê Đức Thịnh", "Ngô Hà My",
            "Bùi Trung Hiếu", "Nguyễn Minh Châu", "Trần Thị Hạnh", "Vũ Hoàng Long", "Lê Bảo An"
        ];
        string[] classes = ["DCCTCT66A", "DCKTKT66B", "DCTDMT66A", "DCCTCT66B", "DCDKDK66A"];
        var students = names.Select((name, i) => new Student
        {
            Code = $"21210{(i + 123):D5}", FullName = name, ClassName = classes[i % classes.Length],
            BirthDate = new DateOnly(2003, i % 12 + 1, 1 + i * 7 % 27)
        }).ToArray();
        db.AddRange(students);
        var random = new Random(182);
        for (int i = 0; i < 4; i++)
        {
            var exam = new Exam
            {
                Name = $"Đợt {4 - i:00}/2026", Language = i == 2 ? "Tiếng Trung" : "Tiếng Anh",
                ExamDate = new DateOnly(2026, 11 - 3 * i, 15), Level = 3, ComputerMark = 5, SpeakingMark = 5
            };
            db.Exams.Add(exam);
            for (int j = 0; j < 12; j++)
            {
                var student = students[(i * 9 + j) % students.Length];
                var low = (j + i) % 5 == 2 || (i == 1 && j == 0);
                decimal Score() => random.Next(low ? 5 : 10, low ? 10 : 20) / 2m;
                db.Results.Add(new ExamResult
                {
                    Student = student, Exam = exam, Computer = Score(), Speaking = low && j % 2 == 0 ? 7m : Score()
                });
            }
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
