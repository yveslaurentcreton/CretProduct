using Api.Lookups;
using Api.Lookups.Answers;
using Api.Products.Attributes;
using Api.Products.Types;

namespace Api.Tests.Products;

public sealed class ProductTypesTests
{
    public static TheoryData<string> TypeKeys => [.. ProductTypes.All.Select(type => type.Key)];

    [Theory]
    [MemberData(nameof(TypeKeys))]
    public void Attributes_OfEveryType_HaveUniqueKeysAndGuidance(string typeKey)
    {
        // Act
        var attributes = ProductTypes.Find(typeKey)!.Attributes;

        // Assert
        Assert.Equal(attributes.Count, attributes.Select(attribute => attribute.Key).Distinct().Count());
        Assert.All(attributes, attribute => Assert.False(string.IsNullOrWhiteSpace(attribute.Guidance)));
    }

    [Theory]
    [MemberData(nameof(TypeKeys))]
    public void Attributes_OfEveryType_StandGroupByGroup(string typeKey)
    {
        // Arrange
        var groups = ProductTypes.Find(typeKey)!.Attributes.Select(attribute => attribute.Group).ToList();

        // Act
        var changes = groups.Zip(groups.Skip(1)).Count(pair => pair.First != pair.Second);

        // Assert
        Assert.Equal(groups.Distinct().Count() - 1, changes);
    }

    [Theory]
    [InlineData("laptop", "Contoso", "Book 17", "Contoso Book 17")]
    [InlineData("laptop", "Contoso", "Contoso Book 17", "Contoso Book 17")]
    [InlineData("game", "Contoso Games", "Sky Harbour", "Sky Harbour")]
    [InlineData("book", "Northwind Press", "Low Tide", "Low Tide")]
    public void NameOf_BrandAndModel_NamesGamesAndBooksByTheirTitle(string typeKey, string brand, string model, string expected)
    {
        // Act
        var name = ProductTypes.Find(typeKey)!.NameOf(brand, model);

        // Assert
        Assert.Equal(expected, name);
    }

    // Two products can only be compared line by line when the same key means the same thing everywhere.
    [Fact]
    public void Attributes_WithTheSameKeyInSeveralTypes_HaveTheSameFormAndUnit()
    {
        // Act
        var byKey = ProductTypes.All.SelectMany(type => type.Attributes).GroupBy(attribute => attribute.Key);

        // Assert
        Assert.All(byKey, group => Assert.Single(group.Select(attribute => (attribute.Label, attribute.Form, attribute.Unit)).Distinct()));
    }

    [Fact]
    public void Choices_OfEveryAttribute_ReferToExistingBroaderChoices()
    {
        // Act
        var choices = ProductTypes.All.SelectMany(type => type.Attributes).OfType<ChoiceAttribute>();

        // Assert
        Assert.All(choices, attribute => Assert.All(
            attribute.Choices.Where(choice => choice.Broader is not null),
            choice => Assert.Contains(choice.Broader, attribute.Options)));
    }

    [Fact]
    public void Specify_ForALaptop_AsksForExactlyTheAttributesOfTheType()
    {
        // Arrange
        var product = new ReportedProduct("Contoso", "Book 17", "CB17-512", []);

        // Act
        var task = LookupTasks.Specify(ProductQuestion.Read("CB17-512")!, product, LaptopType.Definition, [], country: null);

        // Assert
        var asked = task.Schema["properties"]!["attributes"]!["properties"]!.AsObject().Select(property => property.Key);
        Assert.Equal(LaptopType.Definition.Attributes.Select(attribute => attribute.Key), asked);
        Assert.False(task.Schema["properties"]!["attributes"]!["additionalProperties"]!.GetValue<bool>());
    }
}
