namespace Melodiy.Features.Common.ModelBinders;

using Melodiy.Features.Common.Services;

using Microsoft.AspNetCore.Mvc.ModelBinding;

/// <summary>
/// Model binder that automatically decodes HashId strings to integers
/// Usage: [FromRoute, ModelBinder(typeof(HashIdModelBinder))] int id
/// </summary>
public sealed class HashIdModelBinder : IModelBinder
{
    private readonly IHashIdService _hashIdService;

    public HashIdModelBinder(IHashIdService hashIdService)
    {
        _hashIdService = hashIdService;
    }

    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        ArgumentNullException.ThrowIfNull(bindingContext);

        var modelName = bindingContext.ModelName;
        var valueProviderResult = bindingContext.ValueProvider.GetValue(modelName);

        if (valueProviderResult == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        var value = valueProviderResult.FirstValue;

        if (string.IsNullOrWhiteSpace(value))
        {
            return Task.CompletedTask;
        }

        // Try to decode the HashId
        if (_hashIdService.TryDecode(value, out var decodedId))
        {
            bindingContext.Result = ModelBindingResult.Success(decodedId);
        }
        else
        {
            // If decoding fails, try parsing as direct integer (for backward compatibility)
            if (int.TryParse(value, out var directId))
            {
                bindingContext.Result = ModelBindingResult.Success(directId);
            }
            else
            {
                bindingContext.ModelState.AddModelError(modelName, $"Invalid ID format: {value}");
            }
        }

        return Task.CompletedTask;
    }
}
