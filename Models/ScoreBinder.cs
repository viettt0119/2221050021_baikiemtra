using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace baithi.Models;

public sealed class ScoreBinder : IModelBinder, IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        context.Metadata.UnderlyingOrModelType == typeof(decimal) ? this : null;

    public Task BindModelAsync(ModelBindingContext context)
    {
        var value = context.ValueProvider.GetValue(context.ModelName);
        if (context.ModelMetadata.IsNullableValueType && string.IsNullOrWhiteSpace(value.FirstValue))
        {
            context.Result = ModelBindingResult.Success(null);
            return Task.CompletedTask;
        }
        context.ModelState.SetModelValue(context.ModelName, value);
        var raw = value.FirstValue?.Trim().Replace(',', '.');
        if (value.Length == 1 && decimal.TryParse(raw, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out var score) && Services.Features.GradePolicy.IsValidScore(score))
            context.Result = ModelBindingResult.Success(score);
        else
            context.ModelState.TryAddModelError(context.ModelName, "Nhập điểm từ 0 đến 10, tối đa hai chữ số thập phân.");
        return Task.CompletedTask;
    }
}
