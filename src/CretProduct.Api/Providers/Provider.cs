namespace Api.Providers;

internal sealed class Provider
{
    public Guid Id { get; private init; } = Guid.CreateVersion7();

    public string Name { get; private set; } = "";

    public ProviderKind Kind { get; private set; }

    // Null for the kind's own address.
    public string? Address { get; private set; }

    public string Model { get; private set; } = "";

    public ProviderEffort Effort { get; private set; }

    // Asks for the faster service, which may cost more or use up more of a subscription. Not for Claude.
    public bool IsFast { get; private set; }

    public string? ProtectedKey { get; private set; }

    public bool IsDefault { get; private set; }

    public DateTimeOffset CreatedAt { get; init; }

    // A key belongs to the address it was entered for. Without this, whoever may change the address could have the
    // stored key sent anywhere.
    public void Change(ProviderSettings settings, string? newProtectedKey)
    {
        var goesElsewhere = settings.Kind != Kind || settings.Address != Address;
        ProtectedKey = newProtectedKey ?? (goesElsewhere ? null : ProtectedKey);
        Name = settings.Name;
        Kind = settings.Kind;
        Address = settings.Address;
        Model = settings.Model;
        Effort = settings.Effort;
        IsFast = settings.IsFast;
    }

    public void SetDefault(bool isDefault) => IsDefault = isDefault;
}
