namespace Melodiy.Features.Common.ModelBinders;

using Microsoft.AspNetCore.Mvc.ModelBinding;

/// <summary>
/// Provides HashIdModelBinder for controller action parameters
/// </summary>
public sealed class HashIdModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // Only bind if explicitly requested via attribute
        // This prevents automatic binding for all integers
        return null;
    }
}
