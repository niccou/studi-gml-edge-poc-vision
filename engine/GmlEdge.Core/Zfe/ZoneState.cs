namespace GmlEdge.Core.Zfe;

/// <summary>Where the truck is, compared with the zone (EN-02, FR-003, FR-005).</summary>
public enum ZoneState
{
    /// <summary>Outside, at the warning distance or more.</summary>
    Far,

    /// <summary>Outside, closer than the warning distance.</summary>
    Approaching,

    /// <summary>Inside, or on a side.</summary>
    Inside,
}
