using GmlEdge.Core.Geo;

namespace GmlEdge.Core.Input;

/// <summary>Reads the outline of a low-emission zone (EN-02, FR-001).</summary>
public static class ZoneReader
{
    private const int MinimumDistinctVertices = 3;

    /// <summary>
    /// Reads every vertex, and refuses the polygon if one is invalid: skipping it would change the shape of
    /// the zone (EN-02, FR-018). O(V) in time and memory.
    /// </summary>
    /// <exception cref="UnusableInputException">The polygon cannot be used.</exception>
    public static async Task<ZoneReading> ReadAsync(Stream json, CancellationToken cancellationToken = default)
    {
        var vertices = new List<GeoPoint>();
        await foreach (var element in JsonPositions.ReadArrayAsync(json, cancellationToken))
        {
            if (!JsonPositions.TryRead(element, out var vertex, out var error))
            {
                throw new UnusableInputException($"sommet {vertices.Count + 1} invalide : {error}");
            }

            vertices.Add(vertex);
        }

        if (vertices.Distinct().Count() < MinimumDistinctVertices)
        {
            throw new UnusableInputException($"au moins {MinimumDistinctVertices} sommets distincts sont nécessaires");
        }

        return new ZoneReading(vertices, WasClosedAutomatically: vertices[0] != vertices[^1]);
    }
}
