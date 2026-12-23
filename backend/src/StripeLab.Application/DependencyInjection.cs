using Microsoft.Extensions.DependencyInjection;
using StripeLab.Application.Issuing.TopUps;

namespace StripeLab.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IssuingTopUpService>();
        return services;
    }
}
