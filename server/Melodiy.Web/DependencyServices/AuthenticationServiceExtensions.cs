namespace Melodiy.Web.DependencyServices;

using Melodiy.Features.Authentication.Options;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

using System.Text;

public static class AuthenticationServiceExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddAuthenticationServices(ConfigurationManager configuration)
        {
            services.AddJwt(configuration);

            return services;
        }

        private void AddJwt(ConfigurationManager configuration)
        {
            var authenticationSettings = configuration.GetSection(AuthenticationSettings.SectionName).Get<AuthenticationSettings>() ?? throw new ArgumentNullException(nameof(AuthenticationSettings));
            services.Configure<AuthenticationSettings>(configuration.GetSection(AuthenticationSettings.SectionName));

            services.AddAuthentication(defaultScheme: JwtBearerDefaults.AuthenticationScheme)
                    .AddJwtBearer(options =>
                     {
                         options.Audience = AuthenticationSettings.Issuer;
                         options.TokenValidationParameters = new TokenValidationParameters
                         {
                             ValidateIssuer = true,
                             ValidateAudience = true,
                             ValidateLifetime = true,
                             ValidateIssuerSigningKey = true,
                             ValidIssuer = AuthenticationSettings.Issuer,
                             ValidAudience = AuthenticationSettings.Audience,
                             IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(authenticationSettings.Secret))
                         };
                     });
        }
    }
}
