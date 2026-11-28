namespace EbaySellerTool.Api.Runs;

public static class RunEndpoints
{
    private const int DefaultTake = 10;
    private const int MaxTake = 100;
    private const string JsonContentType = "application/json";

    public static IEndpointRouteBuilder MapRunEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapPost("/batches/{batchId:int}/runs", async (int batchId, StartRunRequest request, RunService service, CancellationToken token) =>
        {
            var result = await service.StartAsync(batchId, request, token);

            return result switch
            {
                { IsBatchFound: false } => Results.NotFound(),
                { Run: { } run } => Results.Created($"/api/runs/{run.Id}", run),
                _ => ApiResults.ConflictProblem(result.Problem)
            };
        });

        routes.MapGet("/runs", (int? take, RunService service, CancellationToken token) =>
            service.ListAsync(Math.Clamp(take ?? DefaultTake, 1, MaxTake), token));

        routes.MapGet("/runs/{runId:int}", async (int runId, RunService service, CancellationToken token) =>
            ApiResults.OkOrNotFound(await service.GetAsync(runId, token)));

        routes.MapGet("/runs/{runId:int}/dry-run-plan", async (int runId, RunService service, CancellationToken token) =>
            await service.GetDryRunPlanAsync(runId, token) is { } plan ? Results.Text(plan, JsonContentType) : Results.NotFound());

        return routes;
    }
}
