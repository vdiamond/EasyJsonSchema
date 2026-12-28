namespace EasyJsonSchema;

internal static class SchemaObjectSerializer
{
    internal static bool TrySerialize(EasyJsonSchema schema, bool writeIndented, out string errorOrSchema)
    {
        if (schema is null)
        {
            errorOrSchema = Messages.SchemaIsNull;
            return false;
        }

        var options = writeIndented ? SerializerOptions.SchemaSerializeIndented : SerializerOptions.SchemaSerializeCompact;
        byte[] bytes;
        try
        {
            bytes = JsonSerializer.SerializeToUtf8Bytes(schema, options);
        }
        catch (JsonException)
        {
            errorOrSchema = Messages.CannotSerialize(nameof(EasyJsonSchema));
            return false;
        }
        catch (NotSupportedException)
        {
            errorOrSchema = Messages.CannotSerialize(nameof(EasyJsonSchema));
            return false;
        }
        catch (InvalidOperationException)
        {
            errorOrSchema = Messages.CannotSerialize(nameof(EasyJsonSchema));
            return false;
        }
        catch (ArgumentException)
        {
            errorOrSchema = Messages.CannotSerialize(nameof(EasyJsonSchema));
            return false;
        }

        if (!SchemaValidator.Validate(bytes, out errorOrSchema))
        {
            return false;
        }

        errorOrSchema = Encoding.UTF8.GetString(bytes);
        return true;
    }
}
