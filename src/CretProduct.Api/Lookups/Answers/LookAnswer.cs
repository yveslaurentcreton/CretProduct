namespace Api.Lookups.Answers;

internal sealed record LookAnswer(IReadOnlyList<SeenPicture> Pictures);

// Number counts the pictures from 1, in the order in which they were given.
internal sealed record SeenPicture(int Number, bool Game, string View, string Title, string Seen, string Version);
