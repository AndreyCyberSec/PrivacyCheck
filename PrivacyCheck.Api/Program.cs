using PrivacyCheck.Api.BackGroundServices;
using PrivacyCheck.Api.Hubs;
using PrivacyCheck.Application;
using PrivacyCheck.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSignalR();
builder.Services.AddCors(options =>
{
    options.AddPolicy("Front", policy =>
        policy.AllowAnyHeader().AllowAnyMethod().AllowCredentials().SetIsOriginAllowed(_ => true));
});
builder.Services.AddHostedService<AnalysisWorker>();
builder.Services.AddHostedService<RetentionCleanupWorker>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("Front");
app.MapControllers();
app.MapHub<AnalysisHub>("/hubs/analysis");

app.Run();
