using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StripeLab.Application.Abstractions;
using StripeLab.Infrastructure.Persistence;
using StripeLab.Infrastructure.Persistence.Repositories;
using StripeLab.Infrastructure.Stripe;

namespace StripeLab.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // ---- SQL Server ----
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' is missing.");
        services.AddDbContext<AppDbContext>(o => o.UseSqlServer(connectionString));
        services.AddScoped<IIssuingTopUpRepository, IssuingTopUpRepository>();

        // ---- Stripe ----
        services.AddOptions<StripeOptions>()
            .Bind(configuration.GetSection(StripeOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(o => o.SecretKey.StartsWith("rk_test_") || o.SecretKey.StartsWith("sk_test_"),
                "Stripe:SecretKey must be a TEST key (rk_test_... or sk_test_...).")
            .ValidateOnStart();

        services.AddHttpClient<IStripeIssuingGateway, StripeIssuingGateway>((sp, http) =>
        {
            var options = sp.GetRequiredService<IOptions<StripeOptions>>().Value;
            http.BaseAddress = new Uri(options.BaseUrl);
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.SecretKey);
            http.DefaultRequestHeaders.Add("Stripe-Version", options.ApiVersion);
        });

        return services;
    }
}
