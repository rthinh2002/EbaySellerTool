namespace EbaySellerTool.Api.Runs;

public sealed record RunStartResult
{
    private RunStartResult(RunDetailsDto? run, string? problem, bool isBatchFound)
    {
        Run = run;
        Problem = problem;
        IsBatchFound = isBatchFound;
    }

    public static RunStartResult BatchNotFound { get; } = new(null, null, isBatchFound: false);

    public RunDetailsDto? Run { get; }

    /// <summary>Why the run couldn't start, such as another run already going for the batch.</summary>
    public string? Problem { get; }

    public bool IsBatchFound { get; }

    public static RunStartResult Started(RunDetailsDto run) => new(run, null, isBatchFound: true);

    public static RunStartResult Rejected(string problem) => new(null, problem, isBatchFound: true);
}
