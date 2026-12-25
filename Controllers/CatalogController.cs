using baithi.Data;
using baithi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace baithi.Controllers;

public abstract class CatalogController<T>(ExamDb db) : Controller where T : Record, new()
{
    protected ExamDb Db => db;
    protected abstract string Label { get; }
    protected static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
    protected abstract Task ValidateAsync(T input);
    protected abstract IQueryable<T> Search(string key);
    protected abstract Task<bool> InUse(int id);
    protected virtual bool LockOnUse => false;
    protected virtual T NewEntry() => new();
    private const string ConflictText = "Dữ liệu đã thay đổi. Hãy tải lại trang trước khi tiếp tục.";

    [HttpGet]
    public async Task<IActionResult> Index(string? q)
    {
        ViewBag.Q = TextKey.Clean(q);
        return View(await Search(TextKey.Fold(q)).AsNoTracking().ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if (!ModelState.IsValid) return BadRequest();
        if (id is null or 0) return View(NewEntry());
        var entity = await Db.Set<T>().FindAsync(id);
        if (entity == null) return NotFound();
        if (LockOnUse && await InUse(entity.Id))
        {
            TempData["Error"] = "Đợt thi đã có kết quả. Không thể thay đổi thông tin và ngưỡng điểm.";
            return RedirectToAction(nameof(Index));
        }
        return View(entity);
    }

    [HttpPost]
    public async Task<IActionResult> Edit([FromRoute] int? id, [FromForm] T input)
    {
        if (input.Id != (id ?? 0) || input.Id < 0) return BadRequest();
        await using var transaction = await Db.Database.BeginTransactionAsync();
        var existing = input.Id == 0 ? null : await Db.Set<T>().FindAsync(input.Id);
        if (input.Id != 0 && existing == null) return NotFound();
        if (existing != null && existing.Version != input.Version)
            ModelState.AddModelError("", ConflictText);
        if (existing != null && LockOnUse && await InUse(existing.Id))
            ModelState.AddModelError("", "Đợt thi đã có kết quả, không thể thay đổi.");
        if (ModelState.IsValid) await ValidateAsync(input);
        if (!ModelState.IsValid) return View(input);
        if (existing == null) Db.Add(input);
        else Db.Entry(existing).CurrentValues.SetValues(input);
        try
        {
            await Db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", ConflictText);
            return View(input);
        }
        TempData["Success"] = $"Đã lưu {Label}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete([FromRoute] int id, Guid version)
    {
        await using var transaction = await Db.Database.BeginTransactionAsync();
        var entity = await Db.Set<T>().FindAsync(id);
        if (entity == null) return NotFound();
        if (entity.Version != version) TempData["Error"] = ConflictText;
        else if (await InUse(id)) TempData["Error"] = $"Không thể xóa {Label} đã có kết quả thi.";
        else
        {
            Db.Remove(entity);
            await Db.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["Success"] = $"Đã xóa {Label}.";
        }
        return RedirectToAction(nameof(Index));
    }
}
