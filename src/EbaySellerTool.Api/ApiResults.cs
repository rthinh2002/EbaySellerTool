namespace EbaySellerTool.Api;

/// <summary>Responses shared by the endpoints, so every endpoint reports the same kind of problem the same way.</summary>
public static class ApiResults
{
    /// <summary>A 400 validation problem for one request field.</summary>
    public static IResult FieldProblem(string field, string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });

    /// <summary>A 409 problem: the request is fine, but something the seller can fix stops it, such as a missing sign-in.</summary>
    public static IResult ConflictProblem(string? message) => Results.Problem(message, statusCode: StatusCodes.Status409Conflict);

    public static IResult OkOrNotFound<TValue>(TValue? value)
        where TValue : class =>
        value is null ? Results.NotFound() : Results.Ok(value);
}
