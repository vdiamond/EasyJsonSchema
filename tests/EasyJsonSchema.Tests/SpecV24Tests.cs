using Fr19User = EasyJsonSchema.Tests.Models.Fr19.User;

namespace EasyJsonSchema.Tests;

public sealed class SpecV24Tests
{
    private const string T128Json = """{"title":"User","description":"Account","$meta":"indexed","properties":[{"name":"email","type":"String","required":true,"title":"Email"},{"name":"status","type":"String","required":true,"$meta":"m","enum":["active","pending"]},{"name":"address","type":"Object","description":"Home","properties":[{"name":"city","type":"String","required":true},{"name":"zip","type":"String"}]}]}""";

    private const string T129Json = """{"description":"","properties":[{"name":"zip","type":"String"},{"name":"tags","type":"String[]","enum":["a"]}]}""";

    private const string T130Compact = """{"properties":[{"name":"tags","type":"String[]","enum":["a"]},{"name":"id","type":"Int32","required":true}]}""";

    private const string T130Indented = "{\n  \"properties\": [\n    {\n      \"name\": \"tags\",\n      \"type\": \"String[]\",\n      \"enum\": [\n        \"a\"\n      ]\n    },\n    {\n      \"name\": \"id\",\n      \"type\": \"Int32\",\n      \"required\": true\n    }\n  ]\n}";

    private const string Fr19Schema = """{"properties":[{"name":"Email","type":"String","required":true},{"name":"Status","type":"String","required":true,"enum":["Active","Pending","Disabled"]},{"name":"PreviousStatus","type":"String","enum":["Active","Pending","Disabled"]},{"name":"History","type":"String[]","required":true,"enum":["Active","Pending","Disabled"]}]}""";

    [Fact]
    public void T128_SerializeSchema_RoundTripsThroughValidateAndDeserialize()
    {
        var schema = CreateT128Schema();
        Assert.True(Check.Service.SerializeEasyJsonSchema(schema, out var json), json);
        Assert.Equal(T128Json, json);

        Check.Schema(json, true);
        Assert.True(Check.Service.DeserializeEasyJsonSchema(json, out var roundTrip, out var error), error);
        Assert.NotNull(roundTrip);
        AssertSameSchema(schema, roundTrip);
    }

    [Fact]
    public void T129_SerializeSchema_OmitsUnsetFieldsAndKeepsEmptyDescription()
    {
        var schema = new SchemaDocument
        {
            Title = null,
            Description = "",
            Properties =
            [
                new PropertyDef
                {
                    Name = "zip",
                    Type = "String",
                    Required = false,
                    Title = null,
                    Enum = null,
                    Properties = null,
                },
                new PropertyDef
                {
                    Name = "tags",
                    Type = "String[]",
                    Enum = ["a"],
                },
            ],
        };

        Assert.True(Check.Service.SerializeEasyJsonSchema(schema, out var json), json);
        Assert.Equal(T129Json, json);

        Assert.True(Check.Service.DeserializeEasyJsonSchema(json, out var roundTrip, out var error), error);
        Assert.NotNull(roundTrip);
        Assert.Equal("", roundTrip.Description);
        Assert.False(roundTrip.Properties[0].Required);
        Assert.Null(roundTrip.Properties[0].Enum);
        Assert.Null(roundTrip.Properties[0].Properties);
    }

    [Fact]
    public void T130_SerializeSchema_WriteIndented_UsesTheSchemaFormat()
    {
        var schema = new SchemaDocument
        {
            Properties =
            [
                new PropertyDef
                {
                    Name = "tags",
                    Type = "String[]",
                    Enum = ["a"],
                },
                new PropertyDef
                {
                    Name = "id",
                    Type = "Int32",
                    Required = true,
                },
            ],
        };

        Assert.True(Check.Service.SerializeEasyJsonSchema(schema, out var compact, false), compact);
        Assert.Equal(T130Compact, compact);
        Assert.True(Check.Service.SerializeEasyJsonSchema(schema, out var indented, true), indented);
        Assert.Equal(T130Indented, indented);
        Assert.DoesNotContain("\r", indented);
    }

    [Fact]
    public void T131_SerializeSchema_NullSchema_ReturnsSchemaIsNull()
    {
        Assert.False(Check.Service.SerializeEasyJsonSchema(null!, out var compact, false));
        Assert.Equal("$: schema is null", compact);

        Assert.False(Check.Service.SerializeEasyJsonSchema(null!, out var indented, true));
        Assert.Equal("$: schema is null", indented);
    }

    [Fact]
    public void T132_SerializeSchema_InvalidRootObjects_ReturnSchemaErrors()
    {
        AssertSerializeFails(
            new SchemaDocument
            {
                Properties =
                [
                    new PropertyDef { Name = "id", Type = "Int32" },
                    new PropertyDef { Name = "id", Type = "Int32" },
                ],
            },
            "id/name: duplicate name");

        AssertSerializeFails(
            new SchemaDocument
            {
                Properties = [new PropertyDef { Name = "age", Type = "Int33" }],
            },
            "age/type: unknown type (types are case-sensitive, e.g. Int32)");

        AssertSerializeFails(
            new SchemaDocument
            {
                Properties = [new PropertyDef { Name = "n", Type = "Int32", Enum = ["1"] }],
            },
            "n/enum: enum only allowed on String or String[]");

        AssertSerializeFails(
            new SchemaDocument
            {
                Properties = [new PropertyDef { Name = "status", Type = "String", Enum = ["a", "b", "a"] }],
            },
            "status/enum: duplicate enum value");

        AssertSerializeFails(
            new SchemaDocument
            {
                Properties = [new PropertyDef { Name = "status", Type = "String", Enum = [] }],
            },
            "status/enum: enum must not be empty");

        AssertSerializeFails(
            new SchemaDocument
            {
                Properties = [new PropertyDef { Name = "", Type = "Int32" }],
            },
            "properties[0]/name: invalid name");

        AssertSerializeFails(
            new SchemaDocument { Properties = [] },
            "$: at least one property required");

        AssertSerializeFails(
            new SchemaDocument { Properties = null! },
            "$/properties: null not allowed");
    }

    [Fact]
    public void T133_SerializeSchema_InvalidNestedObjects_ReturnSchemaErrors()
    {
        AssertSerializeFails(
            new SchemaDocument
            {
                Properties = [new PropertyDef { Name = "address", Type = "Object", Properties = null }],
            },
            "address/properties: properties required for Object");

        AssertSerializeFails(
            new SchemaDocument
            {
                Properties =
                [
                    new PropertyDef
                    {
                        Name = "age",
                        Type = "Int32",
                        Properties = [new PropertyDef { Name = "x", Type = "String" }],
                    },
                ],
            },
            "age/properties: properties not allowed for Int32");

        AssertSerializeFails(
            new SchemaDocument
            {
                Properties =
                [
                    new PropertyDef
                    {
                        Name = "address",
                        Type = "Object",
                        Properties = [null!],
                    },
                ],
            },
            "address.properties[0]: null not allowed");

        var loop = new PropertyDef { Name = "address", Type = "Object" };
        loop.Properties = [loop];
        AssertSerializeFails(
            new SchemaDocument { Properties = [loop] },
            "$: cannot serialize EasyJsonSchema");
    }

    [Fact]
    public void T134_SerializeGeneratedUserSchema_MatchesCompactGeneration()
    {
        Assert.True(Check.Service.GenerateEasyJsonSchema<Fr19User>(out var generated), generated);
        Assert.Equal(Fr19Schema, generated);
        Assert.True(Check.Service.DeserializeEasyJsonSchema(generated, out var schema, out var error), error);
        Assert.NotNull(schema);

        Assert.True(Check.Service.SerializeEasyJsonSchema(schema, out var serialized), serialized);
        Assert.Equal(generated, serialized);
        Check.Schema(serialized, true);
    }

    #region private

    private static SchemaDocument CreateT128Schema()
    {
        return new SchemaDocument
        {
            Title = "User",
            Description = "Account",
            Meta = "indexed",
            Properties =
            [
                new PropertyDef
                {
                    Name = "email",
                    Type = "String",
                    Required = true,
                    Title = "Email",
                },
                new PropertyDef
                {
                    Name = "status",
                    Type = "String",
                    Required = true,
                    Enum = ["active", "pending"],
                    Meta = "m",
                },
                new PropertyDef
                {
                    Name = "address",
                    Type = "Object",
                    Description = "Home",
                    Properties =
                    [
                        new PropertyDef
                        {
                            Name = "city",
                            Type = "String",
                            Required = true,
                        },
                        new PropertyDef
                        {
                            Name = "zip",
                            Type = "String",
                            Required = false,
                        },
                    ],
                },
            ],
        };
    }

    private static void AssertSerializeFails(SchemaDocument schema, string expectedError)
    {
        Assert.False(Check.Service.SerializeEasyJsonSchema(schema, out var errorOrSchema));
        Assert.Equal(expectedError, errorOrSchema);
        Assert.False(errorOrSchema.StartsWith('{'));
    }

    private static void AssertSameSchema(SchemaDocument expected, SchemaDocument actual)
    {
        Assert.Equal(expected.Title, actual.Title);
        Assert.Equal(expected.Description, actual.Description);
        Assert.Equal(expected.Meta, actual.Meta);
        AssertSameProperties(expected.Properties, actual.Properties);
    }

    private static void AssertSameProperties(IReadOnlyList<PropertyDef> expected, IReadOnlyList<PropertyDef> actual)
    {
        Assert.Equal(expected.Count, actual.Count);
        for (var index = 0; index < expected.Count; index++)
        {
            var left = expected[index];
            var right = actual[index];
            Assert.Equal(left.Name, right.Name);
            Assert.Equal(left.Type, right.Type);
            Assert.Equal(left.Required, right.Required);
            Assert.Equal(left.Title, right.Title);
            Assert.Equal(left.Description, right.Description);
            Assert.Equal(left.Meta, right.Meta);
            Assert.Equal(left.Enum, right.Enum);
            if (left.Properties is null)
            {
                Assert.Null(right.Properties);
                continue;
            }

            Assert.NotNull(right.Properties);
            AssertSameProperties(left.Properties, right.Properties);
        }
    }

    #endregion
}
