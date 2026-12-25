using baithi.Models;
using baithi.Services.Features;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace baithi.Data;

public static class TextKey
{
    public static string Clean(string? value) => Regex.Replace(value?.Trim() ?? "", @"\s+", " ");
    public static string Fold(string? value) => new string(Clean(value).Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
        .ToArray()).ToLowerInvariant().Replace('đ', 'd');
}

public class Staff
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string UserName { get; set; } = "";
    public string PasswordHash { get; set; } = "";
}

public class ExamDb(DbContextOptions<ExamDb> options) : DbContext(options)
{
    public DbSet<Staff> Staff => Set<Staff>();
    public DbSet<SeedMarker> SeedMarkers => Set<SeedMarker>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Exam> Exams => Set<Exam>();
    public DbSet<ExamResult> Results => Set<ExamResult>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Staff>().HasIndex(s => s.UserName).IsUnique();
        model.Entity<Student>().HasIndex(x => x.Code).IsUnique();
        model.Entity<Exam>().HasIndex(x => x.SearchKey).IsUnique();
        var result = model.Entity<ExamResult>();
        result.HasIndex(x => new { x.StudentId, x.ExamId }).IsUnique();
        result.HasOne(x => x.Student).WithMany(x => x.Results).OnDelete(DeleteBehavior.Restrict);
        result.HasOne(x => x.Exam).WithMany(x => x.Results).OnDelete(DeleteBehavior.Restrict);
        result.HasOne<ExamResult>().WithMany().HasForeignKey(r => r.ComputerSourceId).OnDelete(DeleteBehavior.Restrict);
        result.HasOne<ExamResult>().WithMany().HasForeignKey(r => r.SpeakingSourceId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Exam>().ToTable(t => t.HasCheckConstraint("CK_Thresholds",
            "ComputerMark BETWEEN 1 AND 1000 AND SpeakingMark BETWEEN 1 AND 1000 AND Level BETWEEN 2 AND 6"));
        result.ToTable(t => t.HasCheckConstraint("CK_Scores",
            "Computer BETWEEN 0 AND 1000 AND Speaking BETWEEN 0 AND 1000 AND (ComputerSourceId IS NULL OR SpeakingSourceId IS NULL)"));
        // Điểm lưu dưới dạng số nguyên theo đơn vị 0,01 để lọc và sắp xếp chính xác trên SQLite.
        foreach (var type in model.Model.GetEntityTypes())
            foreach (var prop in type.GetProperties().Where(p => p.ClrType == typeof(decimal)))
                model.Entity(type.ClrType).Property<decimal>(prop.Name)
                    .HasConversion(v => (int)(v * 100), v => v / 100m);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<Record>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified))
        {
            entry.Entity.Version = Guid.NewGuid();
            switch (entry.Entity)
            {
                case Student s:
                    s.Code = s.Code.Trim().ToUpperInvariant();
                    s.FullName = TextKey.Clean(s.FullName);
                    s.ClassName = TextKey.Clean(s.ClassName);
                    s.SearchKey = TextKey.Fold($"{s.Code} {s.FullName} {s.ClassName}");
                    break;
                case Exam e:
                    e.Name = TextKey.Clean(e.Name);
                    e.Language = TextKey.Clean(e.Language);
                    e.SearchKey = TextKey.Fold(e.Name) + "|" + TextKey.Fold(e.Language);
                    break;
                case ExamResult r:
                    r.Passed = GradePolicy.Evaluate(r);
                    r.UpdatedAt = DateTime.UtcNow;
                    break;
            }
        }
        return base.SaveChangesAsync(cancellationToken);
    }
}
