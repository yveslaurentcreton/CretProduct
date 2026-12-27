namespace Api.Pages;

internal static class ImageRoutes
{
    public const string Prefix = "/api/images";

    public static string UrlOf(string fileName) => $"{Prefix}/{fileName}";

    // The name follows from the content, so a stored image never changes.
    public static void MapImages(this IEndpointRouteBuilder routes) => routes.MapGet(Prefix + "/{fileName}", (string fileName, ImageStore images, HttpContext context) =>
    {
        if (images.FindFile(fileName) is not { } path)
        {
            return Results.NotFound();
        }

        context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        context.Response.Headers.XContentTypeOptions = "nosniff";
        return Results.File(path, ImageStore.MediaTypeOf(path));
    });
}
