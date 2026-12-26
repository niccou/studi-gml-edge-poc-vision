using System.Runtime.CompilerServices;
using System.Text.Json;
using GmlEdge.Core.Geo;

namespace GmlEdge.Core.Input;

internal static class JsonPositions
{
    // A small buffer returns the points located before a corruption, even in a short file (research.md R1).
    private static readonly JsonSerializerOptions StreamingOptions = new() { DefaultBufferSize = 128 };

    public static async IAsyncEnumerable<JsonElement> ReadArrayAsync(
        Stream json,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (json.CanSeek && json.Length == 0)
        {
            throw new UnusableInputException("fichier vide");
        }

        await using var elements = JsonSerializer
            .DeserializeAsyncEnumerable<JsonElement>(json, StreamingOptions, cancellationToken)
            .GetAsyncEnumerator(cancellationToken);

        while (await MoveNextAsync(elements))
        {
            yield return elements.Current;
        }
    }

    public static bool TryRead(JsonElement element, out GeoPoint position, out string? error)
    {
        position = default;
        if (element.ValueKind is not JsonValueKind.Object)
        {
            error = "un objet avec « lat » et « lon » est attendu";
            return false;
        }

        if (!TryReadNumber(element, "lat", out var latitude) || !TryReadNumber(element, "lon", out var longitude))
        {
            error = "« lat » ou « lon » est absent ou n'est pas un nombre";
            return false;
        }

        position = new GeoPoint(latitude, longitude);
        error = position.IsValid ? null : "coordonnées hors limites";
        return position.IsValid;
    }

    public static bool TryGetProperty(JsonElement element, string name, out JsonElement property)
    {
        try
        {
            return element.TryGetProperty(name, out property);
        }
        catch (InvalidOperationException)
        {
            // Valid JSON may hold a field name with an escape such as "\ud800" that is not valid text.
            property = default;
            return false;
        }
    }

    private static async Task<bool> MoveNextAsync(IAsyncEnumerator<JsonElement> elements)
    {
        try
        {
            return await elements.MoveNextAsync();
        }
        catch (JsonException exception)
        {
            var line = exception.LineNumber + 1;
            throw new UnusableInputException($"JSON invalide à la ligne {line}, une liste complète est attendue", exception);
        }
    }

    private static bool TryReadNumber(JsonElement element, string name, out double value)
    {
        value = 0;
        return TryGetProperty(element, name, out var property)
            && property.ValueKind is JsonValueKind.Number
            && property.TryGetDouble(out value);
    }
}
