using Api.Providers;

namespace Api.Lookups;

internal enum LookupState
{
    Queued,
    Running,
    Answered,
    NotFound,
    Failed,
}

internal sealed class Lookup
{
    public Guid Id { get; private init; } = Guid.CreateVersion7();

    public string Question { get; private init; } = "";

    public string QuestionKey { get; private init; } = "";

    public string? ExpectedType { get; private init; }

    public bool Refresh { get; private init; }

    // Answers from storage cost nothing and do not count for the daily maximum.
    public bool IsFromStorage { get; private init; }

    public Guid? ProviderId { get; private init; }

    public string ProviderName { get; private init; } = "";

    public string ModelName { get; private init; } = "";

    public LookupState State { get; private set; }

    public string? Failure { get; private set; }

    // Set as soon as there is something to read, which may be before the lookup is finished.
    public Guid? ProductId { get; private set; }

    public ProviderUsage Usage { get; private set; } = ProviderUsage.None;

    public DateTimeOffset CreatedAt { get; private init; }

    public DateTimeOffset? StartedAt { get; private set; }

    public DateTimeOffset? FinishedAt { get; private set; }

    public bool IsFinished => State is LookupState.Answered or LookupState.NotFound or LookupState.Failed;

    public static Lookup Queue(ProductQuestion question, string? expectedType, bool refresh, Provider provider, DateTimeOffset now) => new()
    {
        Question = question.Text,
        QuestionKey = question.Key,
        ExpectedType = expectedType,
        Refresh = refresh,
        ProviderId = provider.Id,
        ProviderName = provider.Name,
        ModelName = provider.Model,
        CreatedAt = now,
    };

    public static Lookup FromStorage(ProductQuestion question, Guid productId, DateTimeOffset now) => new()
    {
        Question = question.Text,
        QuestionKey = question.Key,
        IsFromStorage = true,
        State = LookupState.Answered,
        ProductId = productId,
        CreatedAt = now,
        FinishedAt = now,
    };

    public void Start(DateTimeOffset now)
    {
        State = LookupState.Running;
        StartedAt = now;
    }

    public void AddUsage(ProviderUsage usage) => Usage = Usage.Add(usage);

    public void Show(Guid productId) => ProductId = productId;

    public void Answer(Guid productId, DateTimeOffset now)
    {
        ProductId = productId;
        Finish(LookupState.Answered, now);
    }

    public void FindNothing(DateTimeOffset now) => Finish(LookupState.NotFound, now);

    public void Fail(string failure, DateTimeOffset now)
    {
        Failure = failure;
        ProductId = null;
        Finish(LookupState.Failed, now);
    }

    private void Finish(LookupState state, DateTimeOffset now)
    {
        State = state;
        FinishedAt = now;
    }
}
