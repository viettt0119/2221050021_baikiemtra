using baithi.Data;
using baithi.Models;
using baithi.Services.Features;
using Microsoft.EntityFrameworkCore;

namespace baithi.Controllers;

public class ExamsController(ExamDb db) : CatalogController<Exam>(db)
{
    protected override string Label => "đợt thi";
    protected override bool LockOnUse => true;
    protected override Exam NewEntry() => new() { ExamDate = Today, Level = 3, ComputerMark = 5, SpeakingMark = 5 };
    protected override IQueryable<Exam> Search(string key) => Db.Exams.Include(x => x.Results)
        .Where(x => x.SearchKey.Contains(key)).OrderByDescending(x => x.ExamDate).ThenBy(x => x.Id);
    protected override Task<bool> InUse(int id) => Db.Results.AnyAsync(x => x.ExamId == id);

    protected override async Task ValidateAsync(Exam input)
    {
        var key = TextKey.Fold(input.Name) + "|" + TextKey.Fold(input.Language);
        if (await Db.Exams.AnyAsync(x => x.SearchKey == key && x.Id != input.Id))
            ModelState.AddModelError(nameof(input.Name), "Đã có đợt thi cùng tên và ngoại ngữ.");
        if (!input.Name.Any(char.IsLetterOrDigit) || input.Name.Contains('|'))
            ModelState.AddModelError(nameof(input.Name), "Tên đợt thi không hợp lệ.");
        if (!input.Language.Any(char.IsLetter) || input.Language.Contains('|'))
            ModelState.AddModelError(nameof(input.Language), "Ngoại ngữ không hợp lệ.");
        if (input.ExamDate.Year < 1900)
            ModelState.AddModelError(nameof(input.ExamDate), "Ngày thi phải từ năm 1900.");
        if (input.ExamDate.Year > 9997)
            ModelState.AddModelError("ExamDate", "Năm thi không hợp lệ.");
    }
}
