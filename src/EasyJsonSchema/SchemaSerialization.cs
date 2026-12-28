using System.Reflection;
using System.Text.Json.Serialization.Metadata;

namespace EasyJsonSchema;

internal static class SchemaSerialization
{
    internal static void Apply(JsonTypeInfo typeInfo)
    {
        if (typeInfo.Kind != JsonTypeInfoKind.Object)
        {
            return;
        }

        if (typeInfo.Type == typeof(EasyJsonSchema))
        {
            ApplyRoot(typeInfo);
            return;
        }

        if (typeInfo.Type == typeof(PropertyDef))
        {
            ApplyDefinition(typeInfo);
        }
    }

    #region private

    private static void ApplyRoot(JsonTypeInfo typeInfo)
    {
        foreach (var property in typeInfo.Properties)
        {
            if (property.AttributeProvider is not PropertyInfo info)
            {
                continue;
            }

            // Root properties is always written, including when the list is null.
            if (info.Name is nameof(EasyJsonSchema.Title) or nameof(EasyJsonSchema.Description) or nameof(EasyJsonSchema.Meta))
            {
                property.ShouldSerialize = static (_, value) => value is not null;
            }
        }
    }

    private static void ApplyDefinition(JsonTypeInfo typeInfo)
    {
        foreach (var property in typeInfo.Properties)
        {
            if (property.AttributeProvider is not PropertyInfo info)
            {
                continue;
            }

            // Name and type stay written even when null, so the output check can report them.
            if (info.Name == nameof(PropertyDef.Required))
            {
                property.ShouldSerialize = static (_, value) => value is true;
                continue;
            }

            if (info.Name is nameof(PropertyDef.Title)
                or nameof(PropertyDef.Description)
                or nameof(PropertyDef.Meta)
                or nameof(PropertyDef.Enum)
                or nameof(PropertyDef.Properties))
            {
                property.ShouldSerialize = static (_, value) => value is not null;
            }
        }
    }

    #endregion
}
