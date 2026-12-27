using System.Text.Json;

namespace Api.Lookups.Answers;

internal sealed record SpecifyAnswer(IReadOnlyList<ReportedPage> Sources, IReadOnlyDictionary<string, IReadOnlyList<Reading>> Attributes, IReadOnlyList<string>? CoverPages = null);

// A value as pages state it, with the pages that do. An attribute without units has none here either.
internal sealed record Reading(JsonElement Value, IReadOnlyList<int> Sources, string? Unit = null);
