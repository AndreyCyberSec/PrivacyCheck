using Microsoft.Extensions.DependencyInjection;
using PrivacyCheck.Application.Interfaces;
using PrivacyCheck.Application.Services;

namespace PrivacyCheck.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAnalysisService, AnalysisService>();
        services.AddScoped<IReportService, ReportService>();
        return services;
    }
}
