using Microsoft.AspNetCore.SignalR;

namespace PrivacyCheck.Api.Hubs;

public class AnalysisHub : Hub
{
    public Task JoinAnalysis(string analysisId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, analysisId);
}
