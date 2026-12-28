namespace Api.Lookups.Answers;

internal sealed record LookAnswer(IReadOnlyList<SeenPicture> Pictures);

// Number counts the pictures from 1, in the order in which they were given. Shown: whether it is the asked title at all.
internal sealed record SeenPicture(int Number, bool Shown, string View, string Title, string Seen, string Version);
