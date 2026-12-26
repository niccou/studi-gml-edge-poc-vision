namespace GmlEdge.Core.Zfe;

/// <summary>Smallest rectangle that holds a polygon, in metres on a local plane (EN-01, FR-002).</summary>
/// <param name="MinX">Western side.</param>
/// <param name="MinY">Southern side.</param>
/// <param name="MaxX">Eastern side.</param>
/// <param name="MaxY">Northern side.</param>
public readonly record struct BoundingBox(double MinX, double MinY, double MaxX, double MaxY)
{
    /// <summary>Tells whether a point is in the box widened by a margin on each side (EN-01, FR-002). O(1).</summary>
    public bool Contains(double x, double y, double margin) =>
        x >= MinX - margin && x <= MaxX + margin && y >= MinY - margin && y <= MaxY + margin;
}
