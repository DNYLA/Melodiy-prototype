using Melodiy.Features.Common.Data;

using Microsoft.EntityFrameworkCore;

namespace Melodiy.Web.DependencyServices;

public static class MelodiyDbContextServiceExtensions
{
    public static IServiceCollection AddMelodiyDbContext(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<MelodiyDbContext>(options => options.UseNpgsql("melodiydb"));

        return services;
    }
}
