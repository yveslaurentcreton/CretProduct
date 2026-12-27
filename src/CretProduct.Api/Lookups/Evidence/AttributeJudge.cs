using System.Text.Json.Nodes;
using Api.Lookups.Answers;
using Api.Products.Attributes;

namespace Api.Lookups.Evidence;

internal enum Certainty
{
    Confirmed,
    Single,
    Disputed,
    Corrected,
}

internal sealed record Statement(JsonValue Value, IReadOnlyList<int> Pages);

internal sealed record JudgedAttribute(JsonValue Value, Certainty Certainty, IReadOnlyList<int> Pages, IReadOnlyList<Statement> Deviations);

internal static class AttributeJudge
{
    private const int EnoughSites = 2;

    public static JudgedAttribute? Judge(AttributeDefinition attribute, IReadOnlyList<Reading> readings, PageWeights weights)
    {
        var statements = Collect(attribute, readings, weights);
        if (statements.Count == 0)
        {
            return null;
        }

        var counted = WithoutUndecidedPages(attribute, statements);
        var leading = Lead(attribute, counted, weights);
        var chosen = Refine(attribute, leading, counted, weights);
        var certainty = CertaintyOf(attribute, PagesSupporting(attribute, chosen, counted), Deviating(attribute, chosen, counted), weights);
        return new JudgedAttribute(chosen.Value, certainty, PagesSupporting(attribute, chosen, statements), Deviating(attribute, chosen, statements));
    }

    // What the pages say stays visible beside the corrected value.
    public static JudgedAttribute Correct(AttributeDefinition attribute, JsonValue corrected, JudgedAttribute? found)
    {
        var statements = found is null ? [] : found.Deviations.Prepend(new Statement(found.Value, found.Pages));
        var deviations = statements.Where(statement => attribute.Compare(statement.Value, corrected) == Agreement.Different);
        return new JudgedAttribute(corrected, Certainty.Corrected, [], [.. deviations]);
    }

    // One statement per different value, however the pages wrote it. The maker's way of writing it is kept.
    private static List<Statement> Collect(AttributeDefinition attribute, IReadOnlyList<Reading> readings, PageWeights weights)
    {
        var statements = new List<Statement>();
        foreach (var reading in readings.OrderByDescending(reading => weights.HasMaker(weights.Known(reading.Sources))))
        {
            var pages = weights.Known(reading.Sources);
            if (pages.Count == 0 || attribute.Normalize(reading.Value, reading.Unit) is not { } value)
            {
                continue;
            }

            var index = statements.FindIndex(statement => attribute.Compare(statement.Value, value) == Agreement.Same);
            if (index < 0)
            {
                statements.Add(new Statement(value, pages));
            }
            else
            {
                statements[index] = statements[index] with { Pages = weights.Known([.. statements[index].Pages, .. pages]) };
            }
        }

        return statements;
    }

    // A page that states two different values does not tell which one is right, so it counts for neither.
    private static List<Statement> WithoutUndecidedPages(AttributeDefinition attribute, List<Statement> statements)
    {
        var undecided = statements
            .SelectMany(statement => Deviating(attribute, statement, statements).SelectMany(other => other.Pages.Intersect(statement.Pages)))
            .ToHashSet();
        return [.. statements.Select(statement => statement with { Pages = [.. statement.Pages.Where(page => !undecided.Contains(page))] })];
    }

    private static List<Statement> Deviating(AttributeDefinition attribute, Statement chosen, List<Statement> statements) =>
        [.. statements.Where(statement => attribute.Compare(statement.Value, chosen.Value) == Agreement.Different)];

    // The maker's page about exactly this product goes first. Then the value that most sites state, and at a tie the
    // maker, then pages that show the exact code, then a database before a shop.
    private static Statement Lead(AttributeDefinition attribute, List<Statement> statements, PageWeights weights) => statements
        .OrderByDescending(statement => weights.HasExactMaker(statement.Pages))
        .ThenByDescending(statement => weights.CountSites(PagesSupporting(attribute, statement, statements)))
        .ThenByDescending(statement => weights.HasMaker(statement.Pages))
        .ThenByDescending(statement => weights.CountExact(statement.Pages))
        .ThenByDescending(statement => weights.HasDatabase(statement.Pages))
        .First();

    // "SSD" becomes "NVMe SSD" once enough sites say so.
    private static Statement Refine(AttributeDefinition attribute, Statement leading, List<Statement> statements, PageWeights weights) => statements
        .Where(statement => attribute.Compare(statement.Value, leading.Value) == Agreement.MoreSpecific)
        .Select(statement => (Statement: statement, Sites: weights.CountSites(PagesSupporting(attribute, statement, statements))))
        .Where(candidate => candidate.Sites >= EnoughSites)
        .OrderByDescending(candidate => candidate.Sites)
        .Select(candidate => candidate.Statement)
        .FirstOrDefault(leading);

    // A page that says the same with more detail supports a value; one with less detail only does not contradict it.
    private static List<int> PagesSupporting(AttributeDefinition attribute, Statement supported, List<Statement> statements) =>
    [
        .. statements
            .Where(statement => attribute.Compare(statement.Value, supported.Value) is Agreement.Same or Agreement.MoreSpecific)
            .SelectMany(statement => statement.Pages)
            .Distinct()
            .Order(),
    ];

    private static Certainty CertaintyOf(AttributeDefinition attribute, List<int> pages, List<Statement> deviations, PageWeights weights)
    {
        var sites = weights.CountSites(pages);
        if (sites < EnoughSites)
        {
            return deviations.Count == 0 ? Certainty.Single : Certainty.Disputed;
        }

        var strongestDeviation = deviations.Select(deviation => weights.CountSites(PagesSupporting(attribute, deviation, deviations))).DefaultIfEmpty(0).Max();
        return weights.HasExactMaker(pages) || sites > strongestDeviation ? Certainty.Confirmed : Certainty.Disputed;
    }
}
