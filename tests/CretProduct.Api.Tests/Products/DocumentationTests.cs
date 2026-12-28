using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Api.Data;
using Api.Lookups;
using Api.Products.Attributes;
using Api.Products.Types;
using Api.Providers;
using Api.Providers.Codex;

namespace Api.Tests.Products;

// The documentation lists the product types and the settings. These tests keep those lists equal to the code.
public sealed partial class DocumentationTests
{
    private static readonly string Docs = Path.Combine(FindRoot(), "docs");

    // To write the page again after a change of a type: UPDATE_DOCS=1 dotnet test
    [Fact]
    public async Task ProductTypesPage_ListsEveryAttributeOfEveryType()
    {
        // Arrange
        var file = Path.Combine(Docs, "product-types.md");
        var expected = PageOfTheTypes();
        if (Environment.GetEnvironmentVariable("UPDATE_DOCS") == "1")
        {
            await File.WriteAllTextAsync(file, expected, TestContext.Current.CancellationToken);
        }

        // Act
        var page = await File.ReadAllTextAsync(file, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(expected, page.ReplaceLineEndings("\n"));
    }

    [Fact]
    public async Task ConfigurationPage_ListsExactlyTheSettingsThatExist()
    {
        // Arrange
        var settings = SettingsOf<DataOptions>(DataOptions.Section)
            .Concat(SettingsOf<LookupOptions>(LookupOptions.Section))
            .Concat(SettingsOf<ProviderOptions>(ProviderOptions.Section))
            .Concat(SettingsOf<CodexOptions>(CodexOptions.Section));

        // Act
        var page = await File.ReadAllTextAsync(Path.Combine(Docs, "configuration.md"), TestContext.Current.CancellationToken);
        var documented = Setting().Matches(page).Select(match => match.Groups[1].Value).Distinct();

        // Assert
        Assert.Equal(settings.Order(StringComparer.Ordinal), documented.Order(StringComparer.Ordinal));
    }

    private static IEnumerable<string> SettingsOf<T>(string section) => typeof(T)
        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
        .Where(property => property.SetMethod is not null)
        .Select(property => $"{section}__{property.Name}");

    private static string PageOfTheTypes()
    {
        var page = new StringBuilder("""
            # Product types

            Every type has a fixed list of attributes, always in this order and always in the same
            form and unit. So two laptops can be compared line by line, whoever made them. What is
            not known stays empty.

            Ask with the key of a type to get exactly its list; without a type, CretProduct finds
            out which one it is. **Product types** in the menu shows the same lists, and
            `GET /api/product-types` gives them to another system.


            """.ReplaceLineEndings("\n"));
        foreach (var type in ProductTypes.All)
        {
            page.Append(Invariant($"## {type.Name}\n\nKey: `{type.Key}`\n\n| Attribute | Key | Form |\n| --- | --- | --- |\n"));
            foreach (var attribute in type.Attributes)
            {
                page.Append(Invariant($"| {attribute.Label} | `{attribute.Key}` | {FormOf(attribute)} |\n"));
            }

            page.Append('\n');
        }

        return $"{page.ToString().TrimEnd('\n')}\n";
    }

    private static string FormOf(AttributeDefinition attribute) => attribute.Form switch
    {
        _ when attribute is NamesAttribute => "Names, separated by commas",
        AttributeForm.Number => attribute.Unit is null ? "Number" : $"Number, in {attribute.Unit}",
        AttributeForm.YesNo => "Yes or no",
        AttributeForm.Choice => string.Join(", ", attribute.Options).Replace("|", "\\|", StringComparison.Ordinal),
        AttributeForm.Resolution => $"Width x height, in {attribute.Unit}",
        AttributeForm.Date => "Date",
        _ => "Text",
    };

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory.FullName, "CretProduct.slnx")))
        {
            directory = directory.Parent ?? throw new DirectoryNotFoundException("The repository was not found above the tests.");
        }

        return directory.FullName;
    }

    private static string Invariant(FormattableString text) => FormattableString.Invariant(text);

    [GeneratedRegex(@"^\| `([A-Z][A-Za-z]+__[A-Za-z]+)` \|", RegexOptions.Multiline)]
    private static partial Regex Setting();
}
