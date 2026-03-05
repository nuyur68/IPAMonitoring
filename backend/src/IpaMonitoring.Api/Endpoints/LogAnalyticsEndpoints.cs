using IpaMonitoring.Modules.LogAnalytics.Application.Interfaces;
using IpaMonitoring.Modules.LogAnalytics.Contracts.Requests;
using IpaMonitoring.Modules.LogAnalytics.Contracts.Responses;

namespace IpaMonitoring.Api.Endpoints;

public static class LogAnalyticsEndpoints
{
    public static RouteGroupBuilder MapLogAnalyticsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/logs").WithTags("Logs");

        group.MapGet("/events", async (int? take, ILogQueryService queryService, CancellationToken cancellationToken) =>
        {
            var requestedTake = Math.Clamp(take ?? 100, 1, 500);
            var events = await queryService.GetRecentAsync(requestedTake, cancellationToken);

            var response = events
                .Select(logEvent => new LogEventResponse(
                    logEvent.Id,
                    logEvent.Timestamp,
                    logEvent.Source,
                    logEvent.Severity.ToString(),
                    logEvent.Message,
                    logEvent.Tags))
                .ToArray();

            return Results.Ok(response);
        });

        group.MapPost("/ingest", async (IngestLogsRequest request, ILogIngestionQueue queue, CancellationToken cancellationToken) =>
        {
            if (request.Lines is null || request.Lines.Count == 0)
            {
                return Results.BadRequest("Request must contain at least one log line.");
            }

            var batchId = await queue.EnqueueAsync(request.Source, request.Lines, cancellationToken);

            return Results.Accepted(
                "/api/v1/logs/events",
                new IngestLogsResponse(batchId, "Queued", request.Lines.Count));
        });

        return group;
    }
}
