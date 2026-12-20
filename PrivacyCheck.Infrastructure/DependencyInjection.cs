
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PrivacyCheck.Infrastructure.Persistence.Context;

namespace PrivacyCheck.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string connectionString =
            configuration.GetConnectionString("PrivacyCheckConnection")
            ?? throw new InvalidOperationException(
                "A conexão com o banco de dados não foi configurada.");

        services.AddDbContext<PrivacyCheckDbContext>(options =>
            options.UseSqlServer(connectionString));

        return services;
    }
}
  