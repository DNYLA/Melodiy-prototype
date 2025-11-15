namespace Melodiy.Features.Common.Attributes;

using Melodiy.Features.Common.ModelBinders;

using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Attribute to mark a parameter as a HashId that should be automatically decoded
/// Usage: [HttpGet("{id}")] public async Task<IActionResult> Get([HashId] int id)
/// </summary>
[AttributeUsage(AttributeTargets.Parameter)]
public sealed class HashIdAttribute : ModelBinderAttribute
{
    public HashIdAttribute()
    {
        BinderType = typeof(HashIdModelBinder);
    }
}
