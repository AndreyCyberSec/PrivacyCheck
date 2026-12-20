using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PrivacyCheck.Application.Interfaces;
using PrivacyCheck.Infrastructure.Crawler;
using PrivacyCheck.Infrastructure.Persistence.Context;
using PrivacyCheck.Infrastructure.Reports;
using PrivacyCheck.Infrastructure.Repositories;
using PrivacyCheck.Infrastructure.Security;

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
                "A conexao com o banco de dados nao foi configurada.");

        services.AddDbContext<PrivacyCheckDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<IAnalysisRepository, AnalysisRepository>();
        services.AddScoped<IUrlSafetyValidator, UrlSafetyValidator>();
        services.AddScoped<IReportPdfGenerator, QuestPdfReportGenerator>();
        services.AddHttpClient("scanner", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("PrivacyCheck/1.0");
        }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
            AllowAutoRedirect = true,
            MaxAutomaticRedirections = 5,
            AutomaticDecompression = System.Net.DecompressionMethods.All
        });
        services.AddScoped<IPageScanner, HttpPageScanner>();
        services.AddScoped<ICrawlerService, HttpCrawlerService>();

        return services;
    }
}
