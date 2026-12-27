using Api.Lookups.Documents;
using Api.Products.Types;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Lookups;

internal sealed record StartLookupBody(string? Query, string? Type, bool Refresh, Guid? ProviderId);

internal static class LookupEndpoints
{
    private const string Route = "/api/lookups";

    public static void MapLookups(this IEndpointRouteBuilder routes)
    {
        routes.MapPost(Route, StartAsync);
        routes.MapGet(Route + "/{id:guid}", ReadAsync);
    }

    private static async Task<Results<Ok<LookupDocument>, Accepted<LookupDocument>, ValidationProblem, ProblemHttpResult>> StartAsync(
        StartLookupBody body,
        StartLookup startLookup,
        LookupDocuments documents,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(body.Query) || body.Query.Length > ProductQuestion.MaximumLength)
        {
            return Invalid("query", $"Give a barcode, type number or name of at most {ProductQuestion.MaximumLength} characters.");
        }

        if (body.Type is not null && ProductTypes.Find(body.Type) is null)
        {
            return Invalid("type", "This product type does not exist.");
        }

        var outcome = await startLookup.ExecuteAsync(new StartLookupRequest(body.Query, body.Type, body.Refresh, body.ProviderId), cancellationToken);
        return outcome switch
        {
            StartLookupOutcome.Answered answered => TypedResults.Ok(await documents.FindAsync(answered.LookupId, cancellationToken)),
            StartLookupOutcome.Started started => TypedResults.Accepted($"{Route}/{started.LookupId}", await documents.FindAsync(started.LookupId, cancellationToken)),
            StartLookupOutcome.NotAQuestion => Invalid("query", "The check digit of this barcode is wrong."),
            StartLookupOutcome.NoProvider => TypedResults.Problem("Add a provider first.", statusCode: StatusCodes.Status409Conflict),
            StartLookupOutcome.MaximumReached reached => TypedResults.Problem(
                $"The maximum of {reached.Maximum} lookups in 24 hours is reached.",
                statusCode: StatusCodes.Status429TooManyRequests),
            _ => throw new System.Diagnostics.UnreachableException(),
        };
    }

    private static async Task<Results<Ok<LookupDocument>, NotFound>> ReadAsync(Guid id, LookupDocuments documents, CancellationToken cancellationToken) =>
        await documents.FindAsync(id, cancellationToken) is { } document ? TypedResults.Ok(document) : TypedResults.NotFound();

    private static ValidationProblem Invalid(string field, string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });
}
